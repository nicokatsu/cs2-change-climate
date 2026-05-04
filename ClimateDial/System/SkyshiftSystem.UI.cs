using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Colossal.UI.Binding;
using Unity.Entities;

namespace ClimateDial
{
    public partial class SkyshiftSystem
    {
        private const string BindingGroup = "ChangeClimate";

        private ValueBinding<string> m_ClimatesBinding;
        private ValueBinding<string> m_CurrentClimateBinding;
        private ValueBinding<string> m_SelectedClimateBinding;

        private void InitializeUIBindings()
        {
            m_ClimatesBinding = new ValueBinding<string>(BindingGroup, "climatesJson", "[]", new StringWriter());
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

            m_ClimatesBinding.Update(ToJson(GetClimateOptions(), currentName));
            m_CurrentClimateBinding.Update(currentName);
            m_SelectedClimateBinding.Update(m_SelectedClimateName ?? string.Empty);
        }

        private static string ToJson(IReadOnlyList<ClimateOption> climates, string currentName)
        {
            var builder = new StringBuilder();
            builder.Append('[');

            for (var i = 0; i < climates.Count; i++)
            {
                if (i > 0)
                    builder.Append(',');

                builder.Append("{\"name\":\"");
                builder.Append(EscapeJson(climates[i].Name));
                builder.Append("\",\"current\":");
                builder.Append(string.Equals(climates[i].Name, currentName, StringComparison.OrdinalIgnoreCase) ? "true" : "false");
                builder.Append(",\"temperatureMin\":");
                builder.Append(FormatFloat(climates[i].TemperatureMin));
                builder.Append(",\"temperatureMax\":");
                builder.Append(FormatFloat(climates[i].TemperatureMax));
                builder.Append(",\"precipitation\":");
                builder.Append(FormatFloat(climates[i].Precipitation));
                builder.Append('}');
            }

            builder.Append(']');
            return builder.ToString();
        }

        private static string EscapeJson(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            return value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n");
        }

        private static string FormatFloat(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
