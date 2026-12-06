using Colossal.Logging;
using Game;
using System;
using System.Diagnostics;
using Game.Modding;
using Game.SceneFlow;

namespace ClimateDial
{
    public class Mod : IMod
    {
        public static ILog log = LogManager.GetLogger($"{nameof(ClimateDial)}.{nameof(Mod)}").SetShowsErrorsInUI(false);
        private ModLocalization m_Localization;

        public void OnLoad(UpdateSystem updateSystem)
        {
            LogEssential($"{nameof(OnLoad)} {typeof(Mod).Assembly.GetName().Version}; climate and terrain preset controls enabled.");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
                LogEssential($"Current mod asset at {asset.path}");

            m_Localization = new ModLocalization(GameManager.instance.localizationManager);
            updateSystem.UpdateAt<SkyshiftSystem>(SystemUpdatePhase.UIUpdate);
        }

        public void OnDispose()
        {
            m_Localization?.Dispose();
            m_Localization = null;
            LogEssential(nameof(OnDispose));
        }

        internal static void LogEssential(string message)
        {
            log.Info(message);
        }

        [Conditional("DEBUG")]
        internal static void LogDiagnostic(string message)
        {
            log.Info(message);
        }

        internal static void LogException(Exception exception, string message)
        {
            log.Info(exception, $"[ERROR] {message}");
        }
    }
}
