using System.Collections.Generic;
using Colossal.UI.Binding;
using Game.Prefabs;
using Game.Prefabs.Climate;
using Unity.Entities;

namespace ClimateDial
{
    public partial class SkyshiftSystem
    {
        private const string BindingGroup = "ChangeClimate";
        private ValueBinding<List<ClimateOption>> m_ClimatesBinding;

        private void InitializeUIBindings()
        {
            m_ClimatesBinding = new ValueBinding<List<ClimateOption>>(BindingGroup, "climates",
                new List<ClimateOption>(), new ListWriter<ClimateOption>(new ValueWriter<ClimateOption>()));
            AddBinding(m_ClimatesBinding);
            AddBinding(new TriggerBinding<string>(BindingGroup, "applyClimate", id => ApplyClimate(id, false), new StringReader()));
            AddBinding(new TriggerBinding<string>(BindingGroup, "syncSunlight", id => ApplyClimate(id, true), new StringReader()));
        }

        private bool TryResolvePreset<T>(Preset requested, out T prefab) where T : PrefabBase
        {
            prefab = null;
            return requested != null && EntityManager.Exists(requested.Entity)
                && m_PrefabSystem.TryGetPrefab(requested.Entity, out prefab) && prefab != null
                && prefab.GetPrefabID().Equals(requested.PrefabId) && m_PrefabSystem.IsAvailable(prefab);
        }

        private sealed class ClimateOption : Preset
        {
            private readonly float m_Min, m_Max, m_Precipitation;

            public ClimateOption(int session, Entity entity, ClimatePrefab prefab, bool current, bool available)
                : base(session, entity, prefab, current, available)
            {
                var range = prefab.temperatureRange;
                m_Min = range.min;
                m_Max = range.max;
                m_Precipitation = prefab.averagePrecipitation;
            }

            protected override int DetailCount => 3;

            protected override void WriteDetails(IJsonWriter writer)
            {
                writer.Write("temperatureMin"); writer.Write(m_Min);
                writer.Write("temperatureMax"); writer.Write(m_Max);
                writer.Write("precipitation"); writer.Write(m_Precipitation);
            }
        }

        private class Preset : IJsonWritable
        {
            public readonly Entity Entity;
            public readonly PrefabID PrefabId;
            public readonly string Id;
            public readonly bool Current;
            private readonly string m_Name;
            private readonly string m_Source;
            private readonly string m_SourceKey;
            private readonly bool m_Available;

            public Preset(int session, Entity entity, PrefabBase prefab, bool current, bool available)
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

            protected virtual int DetailCount => 0;
            protected virtual void WriteDetails(IJsonWriter writer) { }

            public void Write(IJsonWriter writer)
            {
                writer.MapBegin((m_SourceKey == null ? 5 : 6) + DetailCount);
                writer.Write("id"); writer.Write(Id);
                writer.Write("name"); writer.Write(m_Name);
                writer.Write("source"); writer.Write(m_Source);
                if (m_SourceKey != null)
                {
                    writer.Write("sourceKey"); writer.Write(m_SourceKey);
                }
                writer.Write("current"); writer.Write(Current);
                writer.Write("available"); writer.Write(m_Available);
                WriteDetails(writer);
                writer.MapEnd();
            }
        }
    }
}
