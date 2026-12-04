using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle
{
    public enum Sfx { Move, Rotate, HardDrop, Lock, Hold, Clear1, Clear2, Clear3, Clear4, TSpin, LevelUp, GameOver, Pause, Start }

    /// <summary>
    /// 効果音を実行時に合成して鳴らす（音声ファイル不要）。
    /// </summary>
    public class SfxPlayer : MonoBehaviour
    {
        private const int Rate = 44100;
        private readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        private AudioSource source;
        public float volume = 0.5f;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;

            clips[Sfx.Move] = Tone("move", 0.035f, 520, 520, Wave.Square, 0.18f);
            clips[Sfx.Rotate] = Tone("rotate", 0.06f, 700, 980, Wave.Square, 0.16f);
            clips[Sfx.HardDrop] = Noise("hard", 0.16f, 140, 0.55f);
            clips[Sfx.Lock] = Tone("lock", 0.07f, 260, 180, Wave.Triangle, 0.35f);
            clips[Sfx.Hold] = Tone("hold", 0.09f, 440, 660, Wave.Triangle, 0.3f);
            clips[Sfx.Clear1] = Arp("c1", new[] { 523f, 659f }, 0.06f, 0.3f);
            clips[Sfx.Clear2] = Arp("c2", new[] { 523f, 659f, 784f }, 0.06f, 0.3f);
            clips[Sfx.Clear3] = Arp("c3", new[] { 523f, 659f, 784f, 988f }, 0.055f, 0.3f);
            clips[Sfx.Clear4] = Arp("c4", new[] { 523f, 659f, 784f, 1047f, 1319f, 1568f }, 0.05f, 0.32f);
            clips[Sfx.TSpin] = Arp("ts", new[] { 392f, 587f, 784f, 1175f }, 0.05f, 0.3f);
            clips[Sfx.LevelUp] = Arp("lv", new[] { 659f, 784f, 988f, 1319f }, 0.08f, 0.28f);
            clips[Sfx.GameOver] = Arp("go", new[] { 392f, 330f, 262f, 196f }, 0.16f, 0.32f);
            clips[Sfx.Pause] = Tone("pause", 0.1f, 880, 440, Wave.Triangle, 0.3f);
            clips[Sfx.Start] = Arp("st", new[] { 392f, 523f, 659f, 784f }, 0.07f, 0.3f);
        }

        public void Play(Sfx s, float pitch = 1f)
        {
            if (source == null || !clips.TryGetValue(s, out var clip)) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }

        private enum Wave { Square, Triangle, Sine }

        private static float Osc(Wave w, float phase)
        {
            // TODO(第10回): 波形
            return 0f;
        }

        private static AudioClip Tone(string name, float dur, float f0, float f1, Wave w, float amp)
        {
            // TODO(第10回): 音程が変わる音
            return Make(name, new float[1]); // 仮：無音
        }

        private static AudioClip Noise(string name, float dur, float lowFreq, float amp)
        {
            // TODO(第10回): ノイズ音
            return Make(name, new float[1]); // 仮：無音
        }

        private static AudioClip Arp(string name, float[] notes, float step, float amp)
        {
            // TODO(第10回): 和音の連続
            return Make(name, new float[1]); // 仮：無音
        }

        private static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
