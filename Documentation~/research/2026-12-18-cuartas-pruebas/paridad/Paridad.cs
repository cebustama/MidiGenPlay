using System; using System.IO; using System.Linq; using NUnit.Framework; using MidiGenPlay.Composition; using F = MidiGenPlay.Composition.QuartalPlanner.Family;
namespace UnityEngine { // lo mínimo para QuartalSettings.cs
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } } }
public class Paridad {
    [Test] public void IgualQueElPrototipoOido() {
        var fam = new[] { F.Minor, F.Major, F.Dominant, F.HalfDiminished, F.MinorSixth, F.Diminished }; int n = 0;
        foreach (var l in File.ReadAllLines(Path.Combine(TestContext.CurrentContext.TestDirectory, "casos.txt"))) {
            var p = l.Split(';'); var ch = p[2].Split(' ').Select(x => x.Split(':')).Select(x => new QuartalPlanner.Chord(int.Parse(x[0]), fam[int.Parse(x[1])])).ToArray();
            var v = QuartalPlanner.Plan(ch, p[1].Split(' ').Select(int.Parse).ToArray(), int.Parse(p[0]));
            Assert.AreEqual(p[3], string.Join("|", v.Select(x => string.Join(" ", x))), l);
            Assert.AreEqual(p[4], string.Join("|", v.Select((x, i) => string.Join(" ", QuartalPlanner.StepUp(x, ch[i].root)))), l); n++; }
        Assert.AreEqual(6000, n); } }
