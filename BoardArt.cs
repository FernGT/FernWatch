using System.Collections.Generic;
using UnityEngine;

namespace FernWatch
{
    internal static class BoardArt
    {
        public const float Width = 1536f, Height = 1132f;

        public static readonly Dictionary<string, Rect> Pieces = new Dictionary<string, Rect>
        {
            { "news", new Rect(0f, 0f, 1120f, 562f) },
            { "tv", new Rect(0f, 570f, 1120f, 562f) },
            { "back", new Rect(1128f, 0f, 66f, 66f) },
            { "back:down", new Rect(1202f, 0f, 66f, 66f) },
            { "back:dim", new Rect(1276f, 0f, 66f, 66f) },
            { "skip", new Rect(1350f, 0f, 66f, 66f) },
            { "skip:down", new Rect(1424f, 0f, 66f, 66f) },
            { "skip:dim", new Rect(1128f, 74f, 66f, 66f) },
            { "play", new Rect(1202f, 74f, 66f, 66f) },
            { "play:down", new Rect(1276f, 74f, 66f, 66f) },
            { "play:dim", new Rect(1350f, 74f, 66f, 66f) },
            { "pause", new Rect(1424f, 74f, 66f, 66f) },
            { "pause:down", new Rect(1128f, 148f, 66f, 66f) },
            { "pause:dim", new Rect(1202f, 148f, 66f, 66f) },
            { "stop", new Rect(1276f, 148f, 66f, 66f) },
            { "stop:down", new Rect(1350f, 148f, 66f, 66f) },
            { "stop:dim", new Rect(1424f, 148f, 66f, 66f) },
            { "sound", new Rect(1128f, 222f, 66f, 66f) },
            { "sound:down", new Rect(1202f, 222f, 66f, 66f) },
            { "sound:dim", new Rect(1276f, 222f, 66f, 66f) },
            { "muted", new Rect(1350f, 222f, 66f, 66f) },
            { "muted:down", new Rect(1424f, 222f, 66f, 66f) },
            { "muted:dim", new Rect(1128f, 296f, 66f, 66f) },
            { "minus", new Rect(1202f, 296f, 66f, 66f) },
            { "minus:down", new Rect(1276f, 296f, 66f, 66f) },
            { "minus:dim", new Rect(1350f, 296f, 66f, 66f) },
            { "plus", new Rect(1424f, 296f, 66f, 66f) },
            { "plus:down", new Rect(1128f, 370f, 66f, 66f) },
            { "plus:dim", new Rect(1202f, 370f, 66f, 66f) },
            { "motd", new Rect(1276f, 370f, 130f, 66f) },
            { "videos", new Rect(1128f, 444f, 240f, 66f) },
            { "motd:down", new Rect(1376f, 444f, 130f, 66f) },
            { "videos:down", new Rect(1128f, 518f, 240f, 66f) },
        };
    }
}
