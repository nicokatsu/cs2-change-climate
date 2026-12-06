using System;
using System.Collections.Generic;
using Colossal.Localization;

namespace ClimateDial
{
    internal sealed class ModLocalization : IDisposable
    {
        private const string TitleKey = "ChangeClimate.TITLE";
        private readonly LocalizationManager m_Manager;
        private readonly Dictionary<string, MemorySource> m_Sources = new Dictionary<string, MemorySource>();

        public ModLocalization(LocalizationManager manager)
        {
            m_Manager = manager;
            AddTitle("en-US", "Change Climate");
            AddTitle("zh-HANS", "更改气候");
            AddTitle("zh-HANT", "更改氣候");
            AddTitle("ja-JP", "気候を変更");
            AddTitle("ko-KR", "기후 변경");
            AddTitle("de-DE", "Klima ändern");
            AddTitle("fr-FR", "Changer le climat");
            AddTitle("es-ES", "Cambiar clima");
            AddTitle("it-IT", "Cambia clima");
            AddTitle("pt-BR", "Alterar clima");
            AddTitle("pl-PL", "Zmień klimat");
            AddTitle("ru-RU", "Изменить климат");

            Mod.LogEssential($"[Localization] Registered {TitleKey} for {m_Sources.Count} locales. Active={manager.activeLocaleId}, fallback={manager.fallbackLocaleId}.");
        }

        private void AddTitle(string locale, string title)
        {
            try
            {
                var source = new MemorySource(new Dictionary<string, string> { [TitleKey] = title });
                m_Manager.AddSource(locale, source);
                m_Sources.Add(locale, source);
                Mod.LogDiagnostic($"[Localization] Registered {locale} {TitleKey}='{title}'.");
            }
            catch (Exception ex)
            {
                Mod.LogException(ex, $"[Localization] Could not register {TitleKey} for {locale}.");
            }
        }

        public void Dispose()
        {
            foreach (var entry in m_Sources)
            {
                try
                {
                    m_Manager.RemoveSource(entry.Key, entry.Value);
                    Mod.LogDiagnostic($"[Localization] Removed {TitleKey} source for {entry.Key}.");
                }
                catch (Exception ex)
                {
                    Mod.LogException(ex, $"[Localization] Could not remove {TitleKey} for {entry.Key}.");
                }
            }
            m_Sources.Clear();
        }
    }
}
