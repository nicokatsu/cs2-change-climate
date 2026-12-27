using System;
using System.Collections.Generic;
using Colossal.UI.Binding;
using Game;
using Game.Prefabs;
using Game.Prefabs.Terrain;
using Game.Rendering;
using Unity.Collections;
using Unity.Entities;

namespace ClimateDial
{
    public partial class SkyshiftSystem
    {
        private TerrainMaterialSystem m_TerrainMaterials;
        private EntityQuery m_RegisteredPrefabs;
        private ValueBinding<List<Preset>> m_TerrainPresets;
        private Entity m_LastTerrain;
        private bool m_TerrainObserved;

        private void InitializeTerrainPresets()
        {
            m_TerrainMaterials = World.GetOrCreateSystemManaged<TerrainMaterialSystem>();
            // The stock terrain presets have PrefabData, but do not declare TerrainRenderSettingsData.
            m_RegisteredPrefabs = GetEntityQuery(ComponentType.ReadOnly<PrefabData>());
            m_TerrainPresets = new ValueBinding<List<Preset>>(BindingGroup, "terrainPresets",
                new List<Preset>(), new ListWriter<Preset>(new ValueWriter<Preset>()));
            AddBinding(m_TerrainPresets);
            AddBinding(new TriggerBinding<string>(BindingGroup, "applyTerrainPreset", ApplyTerrainPreset, new StringReader()));
        }

        private void ResetTerrainPresets()
        {
            m_TerrainObserved = false;
            m_LastTerrain = Entity.Null;
            m_TerrainPresets.Update(new List<Preset>());
        }

        private bool TerrainCityReady => CityReady && m_TerrainMaterials.currentTerrainRenderSettings != Entity.Null;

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
            var options = new List<Preset>();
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
                                options.Add(new Preset(m_LoadSession, entity, prefab, current, available));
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
                Mod.LogException(ex, $"[Terrain] Failed to enumerate registered presets for load {m_LoadSession}.");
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
                if (!TerrainCityReady || !TryResolvePreset(requested, out TerrainRenderSettingsPrefab prefab))
                {
                    Mod.LogEssential($"[Terrain] Skipped stale or unavailable selection '{id}'; current={previous}, load={m_LoadSession}.");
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
    }
}
