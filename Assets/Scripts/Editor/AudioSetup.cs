using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace SecondLife.EditorTools
{
    /// <summary>
    /// Creates placeholder audio (a short music loop and a click) and the MainMixer asset
    /// with Music/SFX groups and the exposed parameters "MusicVolume" and "SFXVolume".
    /// </summary>
    internal static class AudioSetup
    {
        private const int Rate = 22050;

        // ------------------------------------------------------------------ placeholder clips

        public static void MusicLoop(string path)
        {
            if (File.Exists(path)) return;

            // C - Am - F - G arpeggio at 90 BPM, played twice. Notes ring out and wrap around so it loops cleanly.
            float[][] chords =
            {
                new[] { 261.63f, 329.63f, 392.00f, 523.25f },
                new[] { 220.00f, 261.63f, 329.63f, 440.00f },
                new[] { 174.61f, 220.00f, 261.63f, 349.23f },
                new[] { 196.00f, 246.94f, 293.66f, 392.00f },
            };
            int[] pattern = { 0, 1, 2, 3, 2, 1, 2, 1 };
            float eighth = 60f / 90f / 2f;
            int bars = 8;
            int total = Mathf.RoundToInt(bars * 8 * eighth * Rate);
            var buf = new float[total];

            for (int bar = 0; bar < bars; bar++)
            {
                float[] chord = chords[bar % 4];
                for (int step = 0; step < 8; step++)
                {
                    int start = Mathf.RoundToInt((bar * 8 + step) * eighth * Rate);
                    AddNote(buf, start, chord[pattern[step]], 0.13f, 0.9f);
                    if (step == 0) AddNote(buf, start, chord[0] / 2f, 0.12f, 2.4f);
                }
            }
            WriteWav(path, buf);
        }

        public static void Click(string path)
        {
            if (File.Exists(path)) return;
            int n = (int)(0.07f * Rate);
            var buf = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float freq = Mathf.Lerp(1400f, 800f, t / 0.07f);
                phase += 2 * Math.PI * freq / Rate;
                buf[i] = (float)Math.Sin(phase) * 0.45f * Mathf.Exp(-t * 60f);
            }
            WriteWav(path, buf);
        }

        private static void AddNote(float[] buf, int start, float freq, float amp, float decay)
        {
            int len = (int)(decay * 2.5f * Rate);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.01f) * Mathf.Exp(-t / decay * 2.2f);
                float s = (float)(Math.Sin(2 * Math.PI * freq * t) + 0.25 * Math.Sin(4 * Math.PI * freq * t));
                buf[(start + i) % buf.Length] += s * env * amp;
            }
        }

        private static void WriteWav(string path, float[] samples)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using var w = new BinaryWriter(File.Create(path));
            int dataBytes = samples.Length * 2;
            w.Write("RIFF".ToCharArray()); w.Write(36 + dataBytes); w.Write("WAVE".ToCharArray());
            w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(dataBytes);
            foreach (float s in samples) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32767));
        }

        // ------------------------------------------------------------------ mixer

        /// <summary>
        /// Creates (or loads) Assets/Audio/MainMixer.mixer: Master -> Music, SFX, with each child's
        /// volume exposed as "MusicVolume" / "SFXVolume". Unity has no public API for building mixers,
        /// so the asset is written in Unity's own YAML format and then imported.
        /// </summary>
        public static AudioMixer Mixer(string path, out AudioMixerGroup musicGroup, out AudioMixerGroup sfxGroup)
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            if (mixer == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, MixerYaml(Path.GetFileNameWithoutExtension(path)));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
                if (mixer == null)
                    Debug.LogError("[Builder] Could not create the AudioMixer. Create it by hand (see README 'Audio'); " +
                                   "volume sliders fall back to AudioSource volume until then.");
            }

            musicGroup = FindGroup(mixer, "Music");
            sfxGroup = FindGroup(mixer, "SFX");
            return mixer;
        }

        private static AudioMixerGroup FindGroup(AudioMixer mixer, string name) =>
            mixer == null ? null : mixer.FindMatchingGroups(name).FirstOrDefault(g => g.name == name);

        private static string NewId() => GUID.Generate().ToString();

        private static string MixerYaml(string mixerName)
        {
            string masterId = NewId(), musicId = NewId(), sfxId = NewId();
            string musicVol = NewId(), sfxVol = NewId();

            string Group(string fileId, string name, string groupId, string volume, string children, string effectFileId) =>
$@"--- !u!243 &{fileId}
AudioMixerGroupController:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {name}
  m_AudioMixer: {{fileID: 24100000}}
  m_GroupID: {groupId}
  m_Children:{children}
  m_Volume: {volume}
  m_Pitch: {NewId()}
  m_Send: 00000000000000000000000000000000
  m_Effects:
  - {{fileID: {effectFileId}}}
  m_UserColorIndex: 0
  m_Mute: 0
  m_Solo: 0
  m_BypassEffects: 0
";
            string Effect(string fileId) =>
$@"--- !u!244 &{fileId}
AudioMixerEffectController:
  m_ObjectHideFlags: 3
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: 
  m_EffectID: {NewId()}
  m_EffectName: Attenuation
  m_MixLevel: {NewId()}
  m_Parameters: []
  m_SendTarget: {{fileID: 0}}
  m_EnableWetMix: 0
  m_Bypass: 0
";
            var sb = new StringBuilder();
            sb.Append("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
            sb.Append(
$@"--- !u!241 &24100000
AudioMixerController:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {mixerName}
  m_OutputGroup: {{fileID: 0}}
  m_MasterGroup: {{fileID: 24300002}}
  m_Snapshots:
  - {{fileID: 24500006}}
  m_StartSnapshot: {{fileID: 24500006}}
  m_SuspendThreshold: -80
  m_EnableSuspend: 1
  m_UpdateMode: 0
  m_ExposedParameters:
  - guid: {musicVol}
    name: {Managers.AudioManager.MusicParam}
  - guid: {sfxVol}
    name: {Managers.AudioManager.SfxParam}
  m_AudioMixerGroupViews:
  - guids:
    - {masterId}
    - {musicId}
    - {sfxId}
    name: View
  m_CurrentViewIndex: 0
  m_TargetSnapshot: {{fileID: 24500006}}
");
            sb.Append(Group("24300002", "Master", masterId, NewId(), "\n  - {fileID: 24300004}\n  - {fileID: 24300006}", "24400002"));
            sb.Append(Group("24300004", "Music", musicId, musicVol, " []", "24400004"));
            sb.Append(Group("24300006", "SFX", sfxId, sfxVol, " []", "24400006"));
            sb.Append(Effect("24400002"));
            sb.Append(Effect("24400004"));
            sb.Append(Effect("24400006"));
            sb.Append(
$@"--- !u!245 &24500006
AudioMixerSnapshotController:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: Snapshot
  m_AudioMixer: {{fileID: 24100000}}
  m_SnapshotID: {NewId()}
  m_FloatValues: {{}}
  m_TransitionOverrides: {{}}
");
            return sb.ToString().Replace("\r\n", "\n");
        }
    }
}
