using System.Net;
using System.Text;
using Microsoft.AspNetCore.Html;
using TekinStore.Models;

namespace TekinStore.Services;

/// <summary>Draws a handle set as SVG. Used wherever a product has no uploaded photo yet.</summary>
public static class LockDrawing
{
    private static int _next;

    private static readonly Dictionary<string, string[]> Metals = new()
    {
        // light edge, face light, face mid, face dark, deep edge, brush line
        ["steel"] = ["#ffffff", "#e9eae9", "#c6c8c8", "#a3a6a7", "#6f7375", "#ffffff"],
        ["black"] = ["#8a8d92", "#4b4e53", "#2c2e32", "#1a1b1e", "#08090a", "#9a9da2"],
        ["graphite"] = ["#d3d6d9", "#94989c", "#6c7074", "#4b4f53", "#2a2d30", "#dfe2e5"],
        ["antique"] = ["#efd3a3", "#b88f58", "#8c6839", "#614522", "#372512", "#f0d6a8"],
    };

    public static IHtmlContent Svg(LockArt art)
    {
        var id = "k" + Interlocked.Increment(ref _next);
        var m = Metals.GetValueOrDefault(art.Finish) ?? Metals["steel"];
        var view = art.Crop switch { "lever" => "30 96 252 252", "key" => "176 226 120 120", _ => art.Pack > 1 ? "-70 0 440 440" : "-36 0 440 440" };
        var s = new StringBuilder();
        s.Append($"<svg class=\"lock\" viewBox=\"{view}\" {(art.Label is null ? "aria-hidden=\"true\"" : $"role=\"img\" aria-label=\"{WebUtility.HtmlEncode(art.Label)}\"")}><defs>");
        s.Append($"<linearGradient id=\"{id}p\" x1=\"0\" x2=\"1\"><stop offset=\"0\" stop-color=\"{m[4]}\"/><stop offset=\".04\" stop-color=\"{m[0]}\"/><stop offset=\".12\" stop-color=\"{m[1]}\"/><stop offset=\".5\" stop-color=\"{m[2]}\"/><stop offset=\".78\" stop-color=\"{m[1]}\"/><stop offset=\".95\" stop-color=\"{m[3]}\"/><stop offset=\"1\" stop-color=\"{m[4]}\"/></linearGradient>");
        s.Append($"<linearGradient id=\"{id}l\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"1\"><stop offset=\"0\" stop-color=\"{m[0]}\"/><stop offset=\".14\" stop-color=\"{m[1]}\"/><stop offset=\".55\" stop-color=\"{m[2]}\"/><stop offset=\".86\" stop-color=\"{m[3]}\"/><stop offset=\"1\" stop-color=\"{m[4]}\"/></linearGradient>");
        s.Append($"<linearGradient id=\"{id}f\" x1=\"0\" y1=\"0\" x2=\"1\" y2=\".5\"><stop offset=\"0\" stop-color=\"{m[3]}\"/><stop offset=\".45\" stop-color=\"{m[4]}\"/><stop offset=\".62\" stop-color=\"{m[0]}\"/><stop offset=\"1\" stop-color=\"{m[3]}\"/></linearGradient>");
        s.Append($"<radialGradient id=\"{id}s\" cx=\".35\" cy=\".3\" r=\".8\"><stop offset=\"0\" stop-color=\"{m[0]}\"/><stop offset=\".5\" stop-color=\"{m[2]}\"/><stop offset=\"1\" stop-color=\"{m[4]}\"/></radialGradient>");
        s.Append($"<pattern id=\"{id}b\" width=\"64\" height=\"5\" patternUnits=\"userSpaceOnUse\"><path d=\"M0 .6H40M22 2H64M6 3.4H50\" stroke=\"{m[5]}\" stroke-width=\".5\" opacity=\".28\"/><path d=\"M10 1.3H60M0 4.3H30\" stroke=\"{m[4]}\" stroke-width=\".4\" opacity=\".22\"/></pattern>");
        s.Append($"<filter id=\"{id}d\" x=\"-30%\" y=\"-60%\" width=\"170%\" height=\"290%\"><feDropShadow dx=\"9\" dy=\"13\" stdDeviation=\"9\" flood-color=\"#000\" flood-opacity=\".42\"/></filter></defs>");
        if (art.Pack > 1)
        {
            s.Append($"<g transform=\"translate(76 -4) scale(.94)\" opacity=\".45\">{Set(art, id)}</g><g transform=\"translate(16 4) scale(.97)\" opacity=\".75\">{Set(art, id)}</g><g transform=\"translate(-46 10)\">{Set(art, id)}</g>");
        }
        else s.Append(Set(art, id));
        return new HtmlString(s.Append("</svg>").ToString());
    }

    private static string Set(LockArt art, string id)
    {
        var s = new StringBuilder();
        s.Append($"<g filter=\"url(#{id}d)\"><rect x=\"200\" y=\"26\" width=\"72\" height=\"388\" rx=\"4\" fill=\"url(#{id}p)\"/><rect x=\"200\" y=\"26\" width=\"72\" height=\"388\" rx=\"4\" fill=\"url(#{id}b)\"/><rect x=\"202.5\" y=\"28.5\" width=\"67\" height=\"383\" rx=\"3\" fill=\"none\" stroke=\"#fff\" stroke-opacity=\".22\"/></g>");
        foreach (var (x, y) in new[] { (215, 46), (257, 46), (215, 394), (257, 394) })
            s.Append($"<circle cx=\"{x}\" cy=\"{y}\" r=\"6.6\" fill=\"#0b0c0d\" opacity=\".55\"/><circle cx=\"{x}\" cy=\"{y}\" r=\"5.4\" fill=\"url(#{id}s)\"/><path d=\"M{x - 3} {y}h6M{x} {y - 3}v6\" stroke=\"#0b0c0d\" stroke-width=\"1.5\" opacity=\".75\"/>");

        s.Append(art.Keyhole == "lever"
            ? "<path d=\"M236 276a8.5 8.5 0 0 1 4.6 15.6l2.6 22h-14.4l2.6-22A8.5 8.5 0 0 1 236 276z\" fill=\"#070808\"/><path d=\"M243 281a8.5 8.5 0 0 1-2.4 10.6l2.6 22\" fill=\"none\" stroke=\"#fff\" stroke-opacity=\".35\"/>"
            : $"<path d=\"M236 262a17 17 0 0 1 9.5 31v27a9.500 9.500 0 0 1-19 0v-27a17 17 0 0 1 9.500-31z\" fill=\"#08090a\"/><path d=\"M236 264.500a14.500 14.500 0 0 1 7.500 27v28a7.500 7.500 0 0 1-15 0v-28a14.500 14.500 0 0 1 7.500-27z\" fill=\"url(#{id}s)\"/><circle cx=\"236\" cy=\"279\" r=\"9.500\" fill=\"url(#{id}p)\" stroke=\"#08090a\" stroke-opacity=\".5\"/><path d=\"M236 272.500l1.800 3-1.800 3 1.800 3-1.800 4\" fill=\"none\" stroke=\"#08090a\" stroke-width=\"2.200\"/>");

        var (body, extra) = art.Style switch
        {
            "titan" => ("M66 147Q38 147 38 171T66 195H262Q265 195 265 191V151Q265 147 262 147Z",
                "<path d=\"M66 150H261\" stroke=\"#fff\" stroke-opacity=\".55\" stroke-width=\"1.600\"/><path d=\"M258 148l6 4v38l-6 4z\" fill=\"#000\" opacity=\".22\"/>"),
            "zeeta" => ("M41 154H262Q265 154 265 157V185Q265 188 262 188H41Q38 188 38 185V157Q38 154 41 154Z",
                "<path d=\"M42 162H262M42 180H262\" stroke=\"#000\" stroke-opacity=\".42\" stroke-width=\"1.800\"/><path d=\"M42 163.600H262M42 181.600H262\" stroke=\"#fff\" stroke-opacity=\".4\"/>"),
            "kaval" => ("M46 161L228 146H240A25 25 0 0 1 240 196H228L46 181Q38 171 46 161Z",
                $"<circle cx=\"240\" cy=\"171\" r=\"25\" fill=\"url(#{id}l)\"/><circle cx=\"240\" cy=\"171\" r=\"20\" fill=\"url(#{id}s)\" opacity=\".55\"/><path d=\"M48 163L226 148.500\" stroke=\"#fff\" stroke-opacity=\".5\"/>"),
            _ => ("M44 154Q38 154 38 160V183Q38 189 44 189L198 190Q236 192 258 194Q268 172 266 150Q236 158 198 155Z",
                $"<path d=\"M168 154.500L198 155Q236 158 266 150Q252 170 226 175Q196 172 168 154.500Z\" fill=\"url(#{id}f)\"/><path d=\"M44 156L170 156\" stroke=\"#fff\" stroke-opacity=\".6\" stroke-width=\"1.400\"/>"),
        };
        s.Append($"<g class=\"lever\"><g filter=\"url(#{id}d)\"><path d=\"{body}\" fill=\"url(#{id}l)\"/></g><path d=\"{body}\" fill=\"url(#{id}b)\"/>{extra}</g>");
        return s.ToString();
    }
}
