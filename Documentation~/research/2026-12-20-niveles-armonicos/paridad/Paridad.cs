// MGP-HARM-LEVEL-1 (V3) · paridad taller → motor: el ProgressionLevelArranger de C# debe escribir, para cada caso,
// la misma línea que arrange() del taller armónico. Los oros se leen del taller, sin copiarlos.
// Uso: node casos.js && dotnet test   (TALLER_ARMONIA cambia la ruta del taller)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using NUnit.Framework;
using A = MidiGenPlay.Composition.ProgressionLevelArranger;

public class Paridad
{
    static string Here([CallerFilePath] string p = "") => Path.GetDirectoryName(p);
    static string Taller => Environment.GetEnvironmentVariable("TALLER_ARMONIA") ?? "D:/Projects/ALWTTT25/Docs/reference/taller-armonia";

    static readonly Dictionary<string, A.Q> QOf = new Dictionary<string, A.Q>
    {
        ["maj"] = A.Q.Maj, ["min"] = A.Q.Min, ["dim"] = A.Q.Dim, ["aug"] = A.Q.Aug, ["maj7"] = A.Q.Maj7, ["m7"] = A.Q.M7, ["7"] = A.Q.Dom7,
        ["hdim7"] = A.Q.HDim7, ["dim7"] = A.Q.Dim7, ["sus2"] = A.Q.Sus2, ["sus4"] = A.Q.Sus4, ["6"] = A.Q.Maj6, ["m6"] = A.Q.M6,
        ["7sus4"] = A.Q.Dom7Sus4, ["9"] = A.Q.Dom9, ["maj9"] = A.Q.Maj9, ["m9"] = A.Q.M9,
    };

    class Prog { public string name; public A.Mode mode; public List<A.Chord> chords; }
    static JsonElement casos;
    static List<Prog> progs;

    [OneTimeSetUp]
    public void Load()
    {
        casos = JsonDocument.Parse(File.ReadAllText(Path.Combine(Here(), "casos.json"))).RootElement;
        progs = casos.GetProperty("progs").EnumerateArray().Select(p => new Prog
        {
            name = p.GetProperty("name").GetString(),
            mode = (A.Mode)Enum.Parse(typeof(A.Mode), p.GetProperty("mode").GetString()),
            chords = p.GetProperty("chords").EnumerateArray().Select(c => c.TryGetProperty("rest", out _)
                ? A.Chord.Rest(c.GetProperty("dur").GetDouble())
                : A.Chord.Of(c.GetProperty("pc").GetInt32(), QOf[c.GetProperty("q").GetString()], c.GetProperty("dur").GetDouble())).ToList(),
        }).ToList();
    }

    static Dictionary<string, string> Oro(string file) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(Taller, "scripts", file))).RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString());

    static void Compare(Dictionary<string, string> exp, Dictionary<string, string> got)
    {
        var bad = exp.Keys.Union(got.Keys).Where(k => !exp.TryGetValue(k, out var e) || !got.TryGetValue(k, out var g) || e != g).ToList();
        foreach (var k in bad.Take(6))
            TestContext.Progress.WriteLine("DISTINTO " + k + "\n  taller: " + (exp.TryGetValue(k, out var e) ? e : "(falta)") + "\n  motor:  " + (got.TryGetValue(k, out var g) ? g : "(falta)"));
        Assert.AreEqual(0, bad.Count, bad.Count + " casos distintos de " + exp.Count);
        TestContext.Progress.WriteLine("idéntico: " + exp.Count + " casos");
    }

    static Dictionary<string, string> SinSemilla(bool legacy)
    {
        var got = new Dictionary<string, string>();
        foreach (var p in progs) foreach (int lvl in new[] { 1, 2, 3 }) foreach (int nV in new[] { 1, 2, 3, 4 }) foreach (int B in new[] { 3, 4 })
            got[$"{p.name} | {p.mode} | N{lvl} | {nV}v | {B}/4"] = A.Show(A.Arrange(p.chords, p.mode, lvl, nV, B, legacy && lvl > 1 ? A.Legacy(lvl) : null), p.mode);
        return got;
    }

    static Dictionary<string, string> ConSemillas(bool legacy)
    {
        var got = new Dictionary<string, string>();
        foreach (var p in progs) foreach (int lvl in new[] { 2, 3 }) foreach (int nV in new[] { 1, 2, 3, 4 }) foreach (int B in new[] { 3, 4 }) foreach (int s in new[] { 1, 7, 42, 2026 })
            got[$"{p.name} | {p.mode} | N{lvl} | {nV}v | {B}/4 | s{s}"] = A.Show(A.Arrange(p.chords, p.mode, lvl, nV, B, legacy ? A.Legacy(lvl) : null, s), p.mode);
        return got;
    }

    // the factory knobs (v6, 2026-12-20)
    [Test] public void OroV6_SinSemilla() => Compare(Oro("oro-v6.json"), SinSemilla(false));
    [Test] public void OroV6_ConSemillas() => Compare(Oro("oro-v6-semillas.json"), ConSemillas(false));
    // the knobs before v6
    [Test] public void OroV4_SinSemilla_Legado() => Compare(Oro("oro-v4.json"), SinSemilla(true));
    [Test] public void OroV5_ConSemillas_Legado() => Compare(Oro("oro-v5.json"), ConSemillas(true));

    [Test]
    public void Escalera_DeIntensidad()
    {
        var exp = casos.GetProperty("escalera").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString());
        var got = new Dictionary<string, string>();
        foreach (var p in progs) for (int it = 0; it <= A.MaxIntensity; it++) foreach (int B in new[] { 3, 4 }) foreach (int? s in new int?[] { null, 7 })
        {
            var k = A.KnobsForIntensity(it, null, null, out int lvl);
            got[$"{p.name} | {p.mode} | I{it} | {B}/4 | {(s.HasValue ? "s" + s : "sin")}"] = A.Show(A.Arrange(p.chords, p.mode, lvl, 3, B, k, s), p.mode);
        }
        Compare(exp, got);
    }

    [Test]
    public void Perillas_Sueltas()
    {
        var exp = new Dictionary<string, string>(); var got = new Dictionary<string, string>();
        foreach (var x in casos.GetProperty("perillas").EnumerateObject())
        {
            var parts = x.Name.Split(new[] { " | " }, StringSplitOptions.None); var p = progs.First(q => q.name == parts[0] && q.mode.ToString() == parts[1]);
            int lvl = x.Value.GetProperty("lvl").GetInt32(); var k = lvl == 2 ? A.Level2() : A.Level3();
            foreach (var o in x.Value.GetProperty("over").EnumerateObject())
            {
                var f = typeof(A.Knobs).GetField(o.Name);
                object v = o.Value.ValueKind == JsonValueKind.True ? true : o.Value.ValueKind == JsonValueKind.False ? false
                    : o.Value.ValueKind == JsonValueKind.Number ? (object)o.Value.GetInt32() : Enum.Parse(f.FieldType, o.Value.GetString(), true);
                f.SetValue(k, v);
            }
            int? s = x.Value.GetProperty("seed").ValueKind == JsonValueKind.Null ? (int?)null : x.Value.GetProperty("seed").GetInt32();
            exp[x.Name] = x.Value.GetProperty("out").GetString();
            got[x.Name] = A.Show(A.Arrange(p.chords, p.mode, lvl, 3, 4, k, s), p.mode);
        }
        Compare(exp, got);
    }
}
