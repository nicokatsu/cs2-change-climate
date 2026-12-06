using System;
using System.Collections.Generic;
using Colossal.Serialization.Entities;
using Colossal.UI.Binding;
using Game;
using Game.Prefabs;
using Game.Prefabs.Terrain;
using Game.Rendering;
using Game.SceneFlow;
using Unity.Collections;
using Unity.Entities;

namespace ClimateDial
{
    public partial class SkyshiftSystem
    {
        private TerrainMaterialSystem m_TerrainMaterials;
        private EntityQuery m_RegisteredPrefabs;
        private ValueBinding<List<TerrainPreset>> m_TerrainPresets;
        private Entity m_LastTerrain;
        private bool m_TerrainObserved;
        private int m_TerrainSession;

        private void InitializeTerrainPresets()
        {
            m_TerrainMaterials = World.GetOrCreateSystemManaged<TerrainMaterialSystem>();
            // The stock terrain presets have PrefabData, but do not declare TerrainRenderSettingsData.
            m_RegisteredPrefabs = GetEntityQuery(ComponentType.ReadOnly<PrefabData>());
            m_TerrainPresets = new ValueBinding<List<TerrainPreset>>(BindingGroup, "terrainPresets",
                new List<TerrainPreset>(), new ListWriter<TerrainPreset>(new ValueWriter<TerrainPreset>()));
            AddBinding(m_TerrainPresets);
            AddBinding(new TriggerBinding<string>(BindingGroup, "applyTerrainPreset", ApplyTerrainPreset, new StringReader()));
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            base.OnGamePreload(purpose, mode);
            m_TerrainSession++;
            m_TerrainObserved = false;
            m_LastTerrain = Entity.Null;
            m_TerrainPresets.Update(new List<TerrainPreset>());
            Mod.LogDiagnostic($"[Terrain] Cleared presets for load {m_TerrainSession}: {purpose}, {mode}.");
        }

        private bool TerrainCityReady => GameManager.instance.gameMode == GameMode.Game
            && !GameManager.instance.isGameLoading && m_TerrainMaterials.currentTerrainRenderSettings != Entity.Null;

        private void UpdateTerrainPresets()
        {
            // Only the mounted terrain section subscribes. Reopen and external preset changes both refresh it.
            if (!m_TerrainPresets.active || !TerrainCityReady)
            {
                m_TerrainObserved = false;
                return;
            }

            if (!m_TerrainObserved || m_LastTerrain != m_TerrainMaterials.currentTerrainRenderSettings)
                RefreshTerrainPresets();
        }

        private void RefreshTerrainPresets()
        {
            m_TerrainObserved = true;
            m_LastTerrain = m_TerrainMaterials.currentTerrainRenderSettings;
            var options = new List<TerrainPreset>();
            try
            {
                if (TerrainCityReady)
                {
                    using var prefabs = m_RegisteredPrefabs.ToComponentDataArray<PrefabData>(Allocator.Temp);
                    foreach (var data in prefabs)
                    {
                        // TryGetPrefab<T> can return true with a null cast when the prefab is a different type.
                        if (!m_PrefabSystem.TryGetPrefab(data, out TerrainRenderSettingsPrefab prefab) || prefab == null)
                            continue;

                        try
                        {
                            if (!m_PrefabSystem.TryGetEntity(prefab, out var entity))
                                continue;
                            bool current = entity == m_LastTerrain;
                            bool available = m_PrefabSystem.IsAvailable(prefab);
                            if (current || available)
                                options.Add(new TerrainPreset(m_TerrainSession, entity, prefab, current, available));
                            Mod.LogDiagnostic($"[Terrain] {prefab.GetPrefabID()} ({entity}): current={current}, available={available}.");
                        }
                        catch (Exception ex)
                        {
                            Mod.LogException(ex, $"[Terrain] Cannot list preset '{prefab.name}' (prefab index {data.m_Index}).");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Mod.LogException(ex, $"[Terrain] Failed to enumerate registered presets for load {m_TerrainSession}.");
            }

            var active = options.Find(option => option.Current);
            if (active == null && m_LastTerrain != Entity.Null && TerrainCityReady)
                Mod.LogEssential($"[Terrain] Current preset {m_LastTerrain} could not be resolved; found {options.Count} options.");
            Mod.LogDiagnostic($"[Terrain] Refreshed {options.Count} presets. Current: {active?.PrefabId.ToString() ?? "(none)"}.");
            m_TerrainPresets.Update(options);
        }

        private void ApplyTerrainPreset(string id)
        {
            var requested = m_TerrainPresets.value.Find(option => option.Id == id);
            var previous = m_TerrainMaterials.currentTerrainRenderSettings;
            try
            {
                if (!TerrainCityReady || requested == null || !EntityManager.Exists(requested.Entity)
                    || !m_PrefabSystem.TryGetPrefab(requested.Entity, out TerrainRenderSettingsPrefab prefab)
                    || prefab == null || !prefab.GetPrefabID().Equals(requested.PrefabId) || !m_PrefabSystem.IsAvailable(prefab))
                {
                    Mod.LogEssential($"[Terrain] Skipped stale or unavailable selection '{id}'; current={previous}, load={m_TerrainSession}.");
                    return;
                }

                if (requested.Entity == previous)
                    return;

                Mod.LogEssential($"[Terrain] Applying {m_PrefabSystem.GetPrefabName(previous)} ({previous}) -> {requested.PrefabId} ({requested.Entity}); spawn filter={prefab.m_SpawnableCategories.m_Climate}.");
                m_TerrainMaterials.currentTerrainRenderSettings = requested.Entity;
            }
            catch (Exception ex)
            {
                Mod.LogException(ex, $"[Terrain] Failed to apply '{id}'; previous={previous}, actual={m_TerrainMaterials.currentTerrainRenderSettings}.");
                // The native setter assigns its entity before applying materials. Restore it on a partial failure.
                if (requested != null && m_TerrainMaterials.currentTerrainRenderSettings == requested.Entity && previous != requested.Entity)
                {
                    try
                    {
                        m_TerrainMaterials.currentTerrainRenderSettings = previous;
                        Mod.LogEssential($"[Terrain] Restored {previous} after the failed switch.");
                    }
                    catch (Exception restoreError)
                    {
                        Mod.LogException(restoreError, $"[Terrain] Failed to restore {previous}.");
                    }
                }
            }
            finally
            {
                RefreshTerrainPresets();
            }
        }

        private sealed class TerrainPreset : IJsonWritable
        {
            public readonly Entity Entity;
            public readonly PrefabID PrefabId;
            public readonly string Id;
            public readonly bool Current;
            private readonly string m_Name;
            private readonly string m_Source;
            private readonly string m_SourceKey;
            private readonly bool m_Available;

            public TerrainPreset(int session, Entity entity, TerrainRenderSettingsPrefab prefab, bool current, bool available)
            {
                Entity = entity;
                PrefabId = prefab.GetPrefabID();
                Id = $"{session}/{entity.Index}/{entity.Version}";
                Current = current;
                m_Name = prefab.name;
                m_Available = available;
                var meta = prefab.asset?.GetMeta();
                m_Source = meta?.platformID;
                if (string.IsNullOrWhiteSpace(m_Source))
                    m_Source = meta?.packageName;
                if (string.IsNullOrWhiteSpace(m_Source) && !prefab.isBuiltin)
                    m_Source = prefab.asset?.name;
                if (string.IsNullOrWhiteSpace(m_Source))
                {
                    m_Source = prefab.isBuiltin ? "Base Game" : "Map";
                    m_SourceKey = prefab.isBuiltin ? "ToolOptions.TOOLTIP_TITLE[AssetPack.BaseGame]" : "GameListScreen.MAP_LABEL";
                }
            }

            public void Write(IJsonWriter writer)
            {
                writer.MapBegin(m_SourceKey == null ? 5 : 6);
                writer.Write("id"); writer.Write(Id);
                writer.Write("name"); writer.Write(m_Name);
                writer.Write("source"); writer.Write(m_Source);
                if (m_SourceKey != null)
                {
                    writer.Write("sourceKey"); writer.Write(m_SourceKey);
                }
                writer.Write("current"); writer.Write(Current);
                writer.Write("available"); writer.Write(m_Available);
                writer.MapEnd();
            }
        }
    }
}
