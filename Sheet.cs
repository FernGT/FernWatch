using System.Collections.Generic;
using UnityEngine;

namespace FernWatch
{
    internal static class Sheet
    {
        public const float Width = 1288f, Height = 3776f;

        public static readonly Dictionary<string, Rect> Pieces = new Dictionary<string, Rect>
        {
            { "watch:face:music", new Rect(0f, 0f, 640f, 480f) },
            { "watch:face:timer", new Rect(648f, 0f, 640f, 480f) },
            { "watch:face:lobby", new Rect(0f, 488f, 640f, 480f) },
            { "watch:face:stats", new Rect(648f, 488f, 640f, 480f) },
            { "watch:face:watch", new Rect(0f, 976f, 640f, 480f) },
            { "watch:face:alerts", new Rect(648f, 976f, 640f, 480f) },
            { "watch:face:board", new Rect(0f, 1464f, 640f, 480f) },
            { "watch:face:report", new Rect(648f, 1464f, 640f, 480f) },
            { "watch:face:help", new Rect(0f, 1952f, 640f, 480f) },
            { "watch:back", new Rect(648f, 1952f, 194f, 156f) },
            { "watch:back:down", new Rect(850f, 1952f, 194f, 156f) },
            { "watch:play", new Rect(1052f, 1952f, 194f, 156f) },
            { "watch:play:down", new Rect(0f, 2440f, 194f, 156f) },
            { "watch:pause", new Rect(202f, 2440f, 194f, 156f) },
            { "watch:pause:down", new Rect(404f, 2440f, 194f, 156f) },
            { "watch:skip", new Rect(606f, 2440f, 194f, 156f) },
            { "watch:skip:down", new Rect(808f, 2440f, 194f, 156f) },
            { "watch:reset", new Rect(1010f, 2440f, 194f, 156f) },
            { "watch:reset:down", new Rect(0f, 2604f, 194f, 156f) },
            { "watch:reset:dim", new Rect(202f, 2604f, 194f, 156f) },
            { "watch:leave", new Rect(404f, 2604f, 194f, 156f) },
            { "watch:leave:down", new Rect(606f, 2604f, 194f, 156f) },
            { "watch:leave:dim", new Rect(808f, 2604f, 194f, 156f) },
            { "music:nocover", new Rect(1010f, 2604f, 152f, 152f) },
            { "watch:wide", new Rect(0f, 2768f, 604f, 112f) },
            { "watch:half", new Rect(612f, 2768f, 296f, 112f) },
            { "watch:minus", new Rect(916f, 2768f, 112f, 112f) },
            { "watch:plus", new Rect(1036f, 2768f, 112f, 112f) },
            { "watch:wide:down", new Rect(0f, 2888f, 604f, 112f) },
            { "watch:half:down", new Rect(612f, 2888f, 296f, 112f) },
            { "watch:minus:down", new Rect(916f, 2888f, 112f, 112f) },
            { "watch:plus:down", new Rect(1036f, 2888f, 112f, 112f) },
            { "watch:wide:dim", new Rect(0f, 3008f, 604f, 112f) },
            { "watch:half:dim", new Rect(612f, 3008f, 296f, 112f) },
            { "watch:minus:dim", new Rect(916f, 3008f, 112f, 112f) },
            { "watch:plus:dim", new Rect(1036f, 3008f, 112f, 112f) },
            { "watch:arrow", new Rect(1156f, 3008f, 100f, 100f) },
            { "watch:logo:0", new Rect(0f, 3128f, 276f, 92f) },
            { "watch:logo:1", new Rect(284f, 3128f, 276f, 92f) },
            { "watch:logo:2", new Rect(568f, 3128f, 276f, 92f) },
            { "watch:logo:3", new Rect(852f, 3128f, 276f, 92f) },
            { "watch:logo:4", new Rect(0f, 3228f, 276f, 92f) },
            { "watch:logo:5", new Rect(284f, 3228f, 276f, 92f) },
            { "watch:goback", new Rect(568f, 3228f, 604f, 62f) },
            { "watch:backhalf", new Rect(0f, 3328f, 296f, 62f) },
            { "watch:nexthalf", new Rect(304f, 3328f, 296f, 62f) },
            { "watch:goback:down", new Rect(608f, 3328f, 604f, 62f) },
            { "watch:backhalf:down", new Rect(0f, 3398f, 296f, 62f) },
            { "watch:nexthalf:down", new Rect(304f, 3398f, 296f, 62f) },
            { "watch:players", new Rect(608f, 3398f, 266f, 58f) },
            { "watch:players:down", new Rect(882f, 3398f, 266f, 58f) },
            { "watch:players:dim", new Rect(0f, 3468f, 266f, 58f) },
            { "watch:row", new Rect(274f, 3468f, 296f, 54f) },
            { "watch:row:down", new Rect(578f, 3468f, 296f, 54f) },
            { "watch:row:me", new Rect(882f, 3468f, 296f, 54f) },
        };
    }
}
