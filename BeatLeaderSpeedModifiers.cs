using HarmonyLib;
using System;
using System.Reflection;

namespace JDFixer
{
    // BeatLeader's BFS/BSF modifiers speed up the song and scale the NJS by NoteSpeed / SongSpeed before our Init patch runs,
    // so notes only get part of the speed-up. Read through reflection to not depend on BeatLeader.
    internal static class BeatLeaderSpeedModifiers
    {
        private static bool initialized;
        private static Func<float> noteJumpSpeedMultiplier;
        private static Func<float> noteSpeed;

        private static void Init()
        {
            if (initialized)
                return;

            initialized = true;

            try
            {
                Type type = AccessTools.TypeByName("BeatLeader.SpeedModifiers");
                if (type == null)
                    return;

                MethodInfo njsMethod = AccessTools.Method(type, "NoteJumpSpeedMultiplier");
                MethodInfo noteSpeedMethod = AccessTools.Method(type, "NoteSpeed");
                if (njsMethod == null || noteSpeedMethod == null)
                    return;

                noteJumpSpeedMultiplier = (Func<float>)Delegate.CreateDelegate(typeof(Func<float>), njsMethod);
                noteSpeed = (Func<float>)Delegate.CreateDelegate(typeof(Func<float>), noteSpeedMethod);
            }
            catch (Exception ex)
            {
                Plugin.Log.Warn("Failed to hook BeatLeader speed modifiers: " + ex.Message);
                noteJumpSpeedMultiplier = null;
                noteSpeed = null;
            }
        }

        // Multiplier BeatLeader applied to the map NJS, 1 when no BeatLeader speed modifier is active
        internal static float NoteJumpSpeedMultiplier()
        {
            Init();
            float multiplier = noteJumpSpeedMultiplier?.Invoke() ?? 1f;
            return multiplier > 0.01f ? multiplier : 1f;
        }

        // How much faster notes actually move in real time (1.1 for BFS, 1.25 for BSF)
        internal static float NoteSpeed()
        {
            Init();
            return noteSpeed?.Invoke() ?? 1f;
        }
    }
}
