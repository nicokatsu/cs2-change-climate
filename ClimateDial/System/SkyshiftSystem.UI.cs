using System;
using System.Collections.Generic;
using Colossal.UI.Binding;
using Unity.Entities;

namespace ClimateDial
{
    public partial class SkyshiftSystem
    {
        private const string BindingGroup = "ChangeClimate";

        private ValueBinding<List<ClimateOptionBinding>> m_ClimatesBinding;
        private ValueBinding<string> m_CurrentClimateBinding;
        private ValueBinding<string> m_SelectedClimateBinding;

        private void InitializeUIBindings()
        {
            m_ClimatesBinding = new ValueBinding<List<ClimateOptionBinding>>(
                BindingGroup,
                "climates",
                new List<ClimateOptionBinding>(),
                new ListWriter<ClimateOptionBinding>(new ValueWriter<ClimateOptionBinding>()));
            m_CurrentClimateBinding = new ValueBinding<string>(BindingGroup, "currentClimate", string.Empty, new StringWriter());
            m_SelectedClimateBinding = new ValueBinding<string>(BindingGroup, "selectedClimate", string.Empty, new StringWriter());

            AddBinding(m_ClimatesBinding);
            AddBinding(m_CurrentClimateBinding);
            AddBinding(m_SelectedClimateBinding);
            AddBinding(new TriggerBinding<string>(BindingGroup, "selectClimate", SelectClimate, new StringReader()));
            AddBinding(new TriggerBinding<string>(BindingGroup, "selectAndApplyClimate", SelectAndApplyClimate, new StringReader()));
        }

        private void SelectClimate(string climateName)
        {
            m_SelectedClimateName = climateName ?? string.Empty;
            RefreshBindings();
        }

        private void SelectAndApplyClimate(string climateName)
        {
            m_SelectedClimateName = climateName ?? string.Empty;
            ApplySelectedClimate();
        }

        private void RefreshBindings()
        {
            var currentClimate = m_ClimateSystem.currentClimate;
            var currentName = currentClimate == Entity.Null ? string.Empty : GetClimateName(currentClimate);

            m_ClimatesBinding.Update(ToClimateOptionBindings(GetClimateOptions(), currentName));
            m_CurrentClimateBinding.Update(currentName);
            m_SelectedClimateBinding.Update(m_SelectedClimateName ?? string.Empty);
        }

        private static List<ClimateOptionBinding> ToClimateOptionBindings(IReadOnlyList<ClimateOption> climates, string currentName)
        {
            var bindings = new List<ClimateOptionBinding>(climates.Count);

            foreach (var climate in climates)
            {
                bindings.Add(new ClimateOptionBinding(
                    climate.Name,
                    string.Equals(climate.Name, currentName, StringComparison.OrdinalIgnoreCase),
                    climate.TemperatureMin,
                    climate.TemperatureMax,
                    climate.Precipitation));
            }

            return bindings;
        }

        private readonly struct ClimateOptionBinding : IJsonWritable
        {
            public ClimateOptionBinding(string name, bool current, float temperatureMin, float temperatureMax, float precipitation)
            {
                Name = name;
                Current = current;
                TemperatureMin = temperatureMin;
                TemperatureMax = temperatureMax;
                Precipitation = precipitation;
            }

            private string Name { get; }
            private bool Current { get; }
            private float TemperatureMin { get; }
            private float TemperatureMax { get; }
            private float Precipitation { get; }

            public void Write(IJsonWriter writer)
            {
                writer.MapBegin(5);

                writer.Write("name");
                writer.Write(Name);

                writer.Write("current");
                writer.Write(Current);

                writer.Write("temperatureMin");
                writer.Write(TemperatureMin);

                writer.Write("temperatureMax");
                writer.Write(TemperatureMax);

                writer.Write("precipitation");
                writer.Write(Precipitation);

                writer.MapEnd();
            }
        }
    }
}
