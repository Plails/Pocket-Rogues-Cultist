using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace FlagellantMod
{
    /// Fair play (2.7.3): the Martyr is a modded class, so
    ///  - he never goes online: the co-op lobby does not open and the network does not start while he is the hero
    ///    (his weapons and items are the mod's own and must not reach players without the mod);
    ///  - his runs give no Steam achievements and send no scores to the Steam leaderboards (they would count as the
    ///    Berserker's progress in the main game).
    internal static class Fair
    {
        public static bool MartyrHero => Flag.Active;

        static float noticeUntil;
        static GameObject host;

        public static void Notice()
        {
            noticeUntil = Time.realtimeSinceStartup + 4f;
            if (host == null)
            {
                host = new GameObject("MartyrFairNotice");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.hideFlags = HideFlags.HideAndDontSave;
                host.AddComponent<FairNotice>();
            }
        }

        internal class FairNotice : MonoBehaviour
        {
            GUIStyle style;
            void OnGUI()
            {
                if (Time.realtimeSinceStartup > noticeUntil) return;
                if (style == null)
                    style = new GUIStyle(GUI.skin.box) { fontSize = Mathf.Max(16, Screen.height / 40), alignment = TextAnchor.MiddleCenter, wordWrap = true };
                string t = Texts.IsRu
                    ? "Мученик - класс из мода, в сетевой игре он недоступен. Выберите другого героя."
                    : "The Martyr is a modded class and can't be played online. Pick another hero.";
                float w = Screen.width * 0.6f, h = Screen.height * 0.12f;
                GUI.Box(new Rect((Screen.width - w) / 2f, Screen.height * 0.4f, w, h), t, style);
            }
        }
    }

    [HarmonyPatch]
    internal static class NoLobbyPatch
    {
        static MethodBase TargetMethod() => AccessTools.Method("NetworkConnectManager:Btn_ShowLobby");
        static bool Prefix()
        {
            if (!Fair.MartyrHero) return true;
            FlagellantPlugin.Log.LogInfo("Martyr: the co-op lobby is not available for a modded class");
            Fair.Notice();
            return false;
        }
    }

    [HarmonyPatch]
    internal static class NoNetworkPatch
    {
        static MethodBase TargetMethod() => AccessTools.Method("NetworkConnectManager:StartBolt");
        static bool Prefix()
        {
            if (!Fair.MartyrHero) return true;
            FlagellantPlugin.Log.LogInfo("Martyr: the network is not started for a modded class");
            Fair.Notice();
            return false;
        }
    }

    /// no Steam leaderboard scores for the Martyr's runs
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.SendSteamScore))]
    internal static class NoScorePatch
    {
        static bool Prefix()
        {
            if (!Fair.MartyrHero) return true;
            FlagellantPlugin.Log.LogInfo("Martyr: score not sent to the Steam leaderboards (modded class)");
            return false;
        }
    }

    /// no Steam achievements for the Martyr's runs
    [HarmonyPatch]
    internal static class NoAchievementPatch
    {
        static bool logged;
        static IEnumerable<MethodBase> TargetMethods()
        {
            var t = AccessTools.TypeByName("SteamStatsAndAchievements");
            if (t == null) return Enumerable.Empty<MethodBase>();
            return AccessTools.GetDeclaredMethods(t).Where(m => m.Name == "UnlockAchievement").Cast<MethodBase>();
        }

        static bool Prefix()
        {
            if (!Fair.MartyrHero) return true;
            if (!logged) { logged = true; FlagellantPlugin.Log.LogInfo("Martyr: Steam achievements skipped (modded class)"); }   // (2.7.7) once, not every call
            return false;
        }
    }
}
