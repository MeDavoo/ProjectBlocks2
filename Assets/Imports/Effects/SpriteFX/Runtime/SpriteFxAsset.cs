using System;
using UnityEngine;

namespace SpriteFX
{
    [CreateAssetMenu(fileName = "SpriteFxAsset", menuName = "SpriteFX/Effect Asset")]
    public class SpriteFxAsset : ScriptableObject
    {
        [Serializable]
        public struct FrameData
        {
            public int ticks;
            public int durationMs;
            public string phase;
        }

        [Serializable]
        public struct TagData
        {
            public string name;
            public int from;
            public int to;
            public bool loop;
        }

        [Serializable]
        public struct EventData
        {
            public int frame;
            public string name;
        }

        [Header("Identity")]
        public string effectName;
        public string effectType;
        public string groupName;
        public string layerSummary;

        [Header("Timing & Canvas")]
        public Vector2Int frameSize;
        public Vector2Int anchorPixels;
        public int fps = 30;
        public int pixelsPerUnit = 16;
        public bool loop;
        public bool hasAddLayer;
        public bool hasEmissiveLayer;

        [Header("Data")]
        public Color[] palette;
        public FrameData[] frames;
        public TagData[] tags;
        public EventData[] events;

        [Header("Sprites")]
        public Sprite[] sprites;
        public Sprite[] baseNoAddSprites;
        public Sprite[] addSprites;
        public Sprite[] emissiveSprites;

        [Header("Unity Animation")]
        public AnimationClip mainClip;
        public AnimationClip startClip;
        public AnimationClip loopClip;
        public AnimationClip endClip;

        public int FrameCount => frames != null ? frames.Length : 0;

        public bool HasSections => TryGetTag("start", out _) || TryGetTag("loop", out _) || TryGetTag("end", out _);

        public int TotalDurationMs
        {
            get
            {
                if (frames == null) return 0;
                int sum = 0;
                for (int i = 0; i < frames.Length; i++)
                    sum += frames[i].durationMs;
                return sum;
            }
        }

        public bool TryGetTag(string tagName, out TagData result)
        {
            if (tags != null)
            {
                for (int i = 0; i < tags.Length; i++)
                {
                    if (string.Equals(tags[i].name, tagName, StringComparison.Ordinal))
                    {
                        result = tags[i];
                        return true;
                    }
                }
            }
            result = default;
            return false;
        }
    }
}
