using System;
using System.Collections.Generic;
using System.Linq;
using Game;
using Game.Prefabs;
using Game.Prefabs.Climate;
using Game.Simulation;
using Game.UI;
using Unity.Collections;
using Unity.Entities;

namespace ClimateDial
{
    public partial class SkyshiftSystem : UISystemBase
    {
        private ClimateSystem m_ClimateSystem;
        private PrefabSystem m_PrefabSystem;
        private EntityQuery m_ClimateQuery;
        private Entity m_LoadedClimate;
        private Entity m_LastSeenClimate;
        private string m_SelectedClimateName;

        protected override void OnCreate()
        {
            base.OnCreate();

            m_ClimateSystem = World.GetOrCreateSystemManaged<ClimateSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_ClimateQuery = GetEntityQuery(
                ComponentType.ReadOnly<ClimateData>(),
                ComponentType.ReadOnly<PrefabData>());

            InitializeUIBindings();
            InitializeTerrainPresets();

            Mod.LogEssential($"{nameof(SkyshiftSystem)} created with UI bindings.");
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();
            UpdateTerrainPresets();

            var currentClimate = m_ClimateSystem.currentClimate;

            if (currentClimate == Entity.Null)
            {
                if (m_LoadedClimate != Entity.Null || m_LastSeenClimate != Entity.Null || !string.IsNullOrEmpty(m_SelectedClimateName))
                {
                    m_LoadedClimate = Entity.Null;
                    m_LastSeenClimate = Entity.Null;
                    m_SelectedClimateName = string.Empty;
                    RefreshBindings();
                }

                return;
            }

            if (m_LoadedClimate == Entity.Null)
            {
                m_LoadedClimate = currentClimate;
                m_LastSeenClimate = currentClimate;
                var currentName = GetClimateName(currentClimate);
                m_SelectedClimateName = currentName;
                LogLoadedClimateState(currentClimate);
                RefreshBindings();
            }
            else if (currentClimate != m_LastSeenClimate)
            {
                Mod.LogEssential($"Current climate changed: {GetClimateName(m_LastSeenClimate)} -> {GetClimateName(currentClimate)}");
                m_LastSeenClimate = currentClimate;
                RefreshBindings();
            }
        }

        private void ApplySelectedClimate()
        {
            if (m_ClimateSystem.currentClimate == Entity.Null)
            {
                RefreshBindings();
                return;
            }

            if (string.IsNullOrWhiteSpace(m_SelectedClimateName))
            {
                RefreshBindings();
                return;
            }

            var matches = GetClimateOptions()
                .Where(climate => string.Equals(climate.Name, m_SelectedClimateName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (matches.Count == 0)
            {
                RefreshBindings();
                return;
            }

            var selected = matches[0];
            var oldClimate = m_ClimateSystem.currentClimate;

            if (oldClimate == selected.Entity)
            {
                RefreshBindings();
                return;
            }

            Mod.LogEssential($"Applying climate override: {GetClimateName(oldClimate)} -> {selected.Name}");
            m_ClimateSystem.currentClimate = selected.Entity;
            m_LastSeenClimate = selected.Entity;
            RefreshBindings();
        }

        private void LogLoadedClimateState(Entity currentClimate)
        {
            Mod.LogEssential($"Loaded city climate: {GetClimateName(currentClimate)} ({currentClimate})");
            Mod.LogDiagnostic("Available climates:");

            foreach (var climate in GetClimateOptions())
            {
                Mod.LogDiagnostic($"- {climate.Name} ({climate.Entity})");
            }
        }

        private IReadOnlyList<ClimateOption> GetClimateOptions()
        {
            var options = new List<ClimateOption>();
            var entities = m_ClimateQuery.ToEntityArray(Allocator.Temp);

            foreach (var entity in entities)
            {
                if (!m_PrefabSystem.TryGetPrefab<ClimatePrefab>(entity, out var climatePrefab))
                    continue;

                var temperatureRange = climatePrefab.temperatureRange;

                options.Add(new ClimateOption(
                    GetPrefabName(climatePrefab, entity),
                    entity,
                    temperatureRange.min,
                    temperatureRange.max,
                    climatePrefab.averagePrecipitation));
            }

            entities.Dispose();

            return options
                .OrderBy(option => option.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private string GetClimateName(Entity entity)
        {
            if (entity == Entity.Null)
                return string.Empty;

            return m_PrefabSystem.TryGetPrefab<ClimatePrefab>(entity, out var climatePrefab)
                ? GetPrefabName(climatePrefab, entity)
                : m_PrefabSystem.GetPrefabName(entity);
        }

        private string GetPrefabName(ClimatePrefab climatePrefab, Entity entity)
        {
            return !string.IsNullOrWhiteSpace(climatePrefab.name)
                ? climatePrefab.name
                : m_PrefabSystem.GetPrefabName(entity);
        }

        private readonly struct ClimateOption
        {
            public ClimateOption(string name, Entity entity, float temperatureMin, float temperatureMax, float precipitation)
            {
                Name = name;
                Entity = entity;
                TemperatureMin = temperatureMin;
                TemperatureMax = temperatureMax;
                Precipitation = precipitation;
            }

            public string Name { get; }
            public Entity Entity { get; }
            public float TemperatureMin { get; }
            public float TemperatureMax { get; }
            public float Precipitation { get; }
        }
    }
}
