using System;
using System.Collections.Generic;
using Colossal.Serialization.Entities;
using Game;
using Game.Prefabs;
using Game.Prefabs.Climate;
using Game.SceneFlow;
using Game.Simulation;
using Game.UI;
using Unity.Collections;
using Unity.Entities;

namespace ClimateDial
{
    public partial class SkyshiftSystem : UISystemBase
    {
        private ClimateSystem m_ClimateSystem;
        private PlanetarySystem m_PlanetarySystem;
        private PrefabSystem m_PrefabSystem;
        private EntityQuery m_ClimateQuery;
        private int m_LoadSession;
        private Entity m_LastSeenClimate;
        private string m_LastClimateDescription;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ClimateSystem = World.GetOrCreateSystemManaged<ClimateSystem>();
            m_PlanetarySystem = World.GetOrCreateSystemManaged<PlanetarySystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_ClimateQuery = GetEntityQuery(
                ComponentType.ReadOnly<ClimateData>(),
                ComponentType.ReadOnly<PrefabData>());

            InitializeUIBindings();
            InitializeTerrainPresets();
            Mod.LogEssential("[Climate] UI ready. Sunlight sync on explicit selection only; native save handling.");
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            m_LoadSession++;
            m_LastSeenClimate = Entity.Null;
            m_LastClimateDescription = null;
            m_ClimatesBinding.Update(new List<ClimateOption>());
            ResetTerrainPresets();
            Mod.LogEssential($"[Climate] Load {m_LoadSession}: {purpose}, {mode}. Cleared preset IDs.");
        }

        private bool CityReady => GameManager.instance.gameMode == GameMode.Game && !GameManager.instance.isGameLoading;

        protected override void OnUpdate()
        {
            base.OnUpdate();
            UpdateTerrainPresets();
            if (CityReady && (m_LastClimateDescription == null || m_ClimateSystem.currentClimate != m_LastSeenClimate))
                RefreshClimates(m_LastClimateDescription == null ? "Loaded city climate" : "Current climate changed externally");
        }

        private string Sunlight => $"latitude={m_PlanetarySystem.latitude}, longitude={m_PlanetarySystem.longitude}, limit={m_PlanetarySystem.sunLimit}";

        private void RefreshClimates(string reason)
        {
            var current = m_ClimateSystem.currentClimate;
            m_LastSeenClimate = current;
            var options = new List<ClimateOption>();
            try
            {
                using var entities = m_ClimateQuery.ToEntityArray(Allocator.Temp);
                foreach (var entity in entities)
                {
                    try
                    {
                        if (!m_PrefabSystem.TryGetPrefab(entity, out ClimatePrefab prefab) || prefab == null)
                        {
                            Mod.LogDiagnostic($"[Climate] Skipping unresolved {entity}.");
                            continue;
                        }

                        bool available = m_PrefabSystem.IsAvailable(prefab);
                        if (available || entity == current)
                            options.Add(new ClimateOption(m_LoadSession, entity, prefab, entity == current, available));
                        Mod.LogDiagnostic($"[Climate] {prefab.GetPrefabID()} ({entity}): available={available}, current={entity == current}, latitude={prefab.m_Latitude}, longitude={prefab.m_Longitude}, limit={prefab.sunLimitRadians}.");
                    }
                    catch (Exception ex)
                    {
                        Mod.LogException(ex, $"[Climate] Cannot list {entity} for load {m_LoadSession}.");
                    }
                }
            }
            catch (Exception ex)
            {
                Mod.LogException(ex, $"[Climate] Cannot enumerate climates for load {m_LoadSession}.");
            }

            var active = options.Find(option => option.Current);
            var previous = m_LastClimateDescription;
            m_LastClimateDescription = active == null ? $"unresolved ({current})" : $"{active.PrefabId} ({current})";
            Mod.LogEssential($"[Climate] {reason}: load={m_LoadSession}, previous={previous ?? "(none)"}, current={m_LastClimateDescription}, options={options.Count}, {Sunlight}.");
            m_ClimatesBinding.Update(options);
        }

        private void ApplyClimate(string id, bool sunlightOnly)
        {
            var requested = m_ClimatesBinding.value.Find(option => option.Id == id);
            var previous = m_ClimateSystem.currentClimate;
            if (!CityReady || previous == Entity.Null || previous != m_LastSeenClimate)
            {
                Mod.LogEssential($"[Climate] Ignored '{id}': ready={CityReady}, observed={m_LastSeenClimate}, current={previous}, load={m_LoadSession}.");
                return;
            }

            ClimatePrefab prefab;
            try
            {
                if (!TryResolvePreset(requested, out prefab) || (sunlightOnly && requested.Entity != previous))
                {
                    Mod.LogEssential($"[Climate] Skipped stale or unavailable selection '{id}', load={m_LoadSession}, sunlightOnly={sunlightOnly}.");
                    RefreshClimates("Selection rejected");
                    return;
                }
            }
            catch (Exception ex)
            {
                Mod.LogException(ex, $"[Climate] Cannot validate '{id}' for load {m_LoadSession}.");
                return;
            }

            var latitude = m_PlanetarySystem.latitude;
            var longitude = m_PlanetarySystem.longitude;
            var limit = m_PlanetarySystem.sunLimit;
            try
            {
                bool reselect = previous == requested.Entity;
                Mod.LogEssential($"[Climate] Applying climate override: {m_LastClimateDescription} -> {requested.PrefabId} ({id}), sunlightOnly={reselect}, before: {Sunlight}.");
                if (!reselect)
                    m_ClimateSystem.currentClimate = requested.Entity;

                // The native climate setter does not perform the editor's planetary update.
                m_PlanetarySystem.latitude = prefab.m_Latitude;
                m_PlanetarySystem.longitude = prefab.m_Longitude;
                m_PlanetarySystem.sunLimit = prefab.sunLimitRadians;
            }
            catch (Exception ex)
            {
                Mod.LogException(ex, $"[Climate] Failed to apply '{id}'; previous={previous}, actual={m_ClimateSystem.currentClimate}.");
                try
                {
                    m_PlanetarySystem.latitude = latitude;
                    m_PlanetarySystem.longitude = longitude;
                    m_PlanetarySystem.sunLimit = limit;
                    if (m_ClimateSystem.currentClimate != previous)
                        m_ClimateSystem.currentClimate = previous;
                }
                catch (Exception restoreError)
                {
                    Mod.LogException(restoreError, $"[Climate] Failed to restore {previous}.");
                }
                RefreshClimates("After failed selection");
                return;
            }

            RefreshClimates("Selection applied");
        }
    }
}
