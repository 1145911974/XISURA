using System.Globalization;
using Jiaolong.Contracts.Models;
using Jiaolong_ControlCenter.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Jiaolong_ControlCenter.Prototype.Controls;

public enum KineticIconKind
{
    // Sidebar (7)
    NavHome,
    NavPerformance,
    NavGpu,
    NavFan,
    NavLighting,
    NavAutomation,
    NavSettings,

    // Mode bar (9)
    ModeOffice,
    ModeGaming,
    ModeTurbo,
    ModeTurboQuiet,
    ModeTurboExtreme,
    ModeCustom,
    ModeCustom1,
    ModeCustom2,
    ModeCustom3,

    // Lighting & MUX (3)
    LidLogo,
    MuxHybrid,
    MuxDiscrete,

    // Automation strategies & customizable icons (10)
    StrategyQuiet,
    StrategyBalanced,
    StrategyResponse,
    TargetOffice,
    TargetGame,
    PerformanceGauge,
    DecisionCpu,
    DecisionGpu,
    DecisionThermal,
    RulesDoc,

    // Quick Menu (20)
    QuickWifi,
    QuickBluetooth,
    QuickTouchpad,
    QuickFn,
    QuickBackplate,
    QuickStrongCooling,
    QuickNumLock,
    QuickCapsLock,
    QuickWinKey,
    QuickOsd,
    QuickRefreshRate,
    QuickAdaptiveMode,
    QuickKeyboardBacklight,
    QuickSystemMute,
    QuickMicrophoneMute,
    QuickKeepAwake,
    QuickAlwaysOnTop,
    QuickDisplayOff,
    QuickScreenshot,
    QuickLockScreen,
}

internal sealed record KineticVectorLayer(
    string Data,
    bool HasStroke = true,
    bool HasFill = false,
    double StrokeThickness = 1.75,
    bool IsAccentFill = false);

internal sealed record KineticPose(
    double X = 0,
    double Y = 0,
    double ScaleX = 1,
    double ScaleY = 1,
    double Rotation = 0);

internal sealed record KineticPartTransition(
    int DelayMs = 0,
    int OnDurationMs = 400,
    int OffDurationMs = 360,
    double BackAmplitude = 0.30,
    bool UseBackEaseOn = true,
    bool ForwardCoastOnOff = false,
    double CoastStepDeg = 180.0,
    double OnSpinDeg = 0.0);

internal sealed record KineticPartDef(
    string Name,
    double PivotX,
    double PivotY,
    IReadOnlyList<KineticVectorLayer> InactiveLayers,
    IReadOnlyList<KineticVectorLayer> ActiveFillLayers,
    IReadOnlyList<KineticVectorLayer> ActiveStrokeLayers,
    IReadOnlyList<KineticVectorLayer> AccentOnlyLayers,
    KineticPose InactivePose,
    KineticPose ActivePose,
    KineticPartTransition Transition);

internal sealed record KineticIconDefinition(
    KineticIconKind Kind,
    IReadOnlyList<KineticPartDef> Parts);

internal static class KineticIconRegistry
{
    // Exact scaled outline derived from Assets/Brand/JiaolongWaveApp.svg (x in [164..1090], y in [138..1138], center 627,638, scale 0.0195)
    public const string BrandHexPath =
        "M 10.62,2.62 C 11.47,2.13 12.53,2.13 13.38,2.62 " +
        "L 19.62,6.25 C 20.50,6.75 21.03,7.63 21.03,8.63 " +
        "V 15.37 C 21.03,16.37 20.50,17.25 19.62,17.75 " +
        "L 13.38,21.38 C 12.53,21.87 11.47,21.87 10.62,21.38 " +
        "L 4.38,17.75 C 3.50,17.25 2.97,16.37 2.97,15.37 " +
        "V 8.63 C 2.97,7.63 3.50,6.75 4.38,6.25 Z";

    public const string BrandWavePath =
        "M 3.05,12.25 C 5.45,13.65 7.45,8.70 10.15,8.70 C 12.85,8.70 14.05,15.15 16.90,15.15 C 18.70,15.15 19.75,13.15 20.95,11.75";

    private static readonly Dictionary<KineticIconKind, KineticIconDefinition> Definitions = BuildAll();

    public static IReadOnlyList<KineticIconKind> GetDefinedKinds() => Definitions.Keys.ToArray();

    public static KineticIconDefinition Get(KineticIconKind kind) =>
        Definitions.TryGetValue(kind, out var def) ? def : Definitions[KineticIconKind.StrategyBalanced];

    private static string RoundedRect(double x, double y, double w, double h, double r)
    {
        r = Math.Min(r, Math.Min(w / 2.0, h / 2.0));
        return string.Create(CultureInfo.InvariantCulture,
            $"M {x + r:F2},{y:F2} H {x + w - r:F2} Q {x + w:F2},{y:F2} {x + w:F2},{y + r:F2} " +
            $"V {y + h - r:F2} Q {x + w:F2},{y + h:F2} {x + w - r:F2},{y + h:F2} " +
            $"H {x + r:F2} Q {x:F2},{y + h:F2} {x:F2},{y + h - r:F2} " +
            $"V {y + r:F2} Q {x:F2},{y:F2} {x + r:F2},{y:F2} Z");
    }

    private static string Circle(double cx, double cy, double r) =>
        string.Create(CultureInfo.InvariantCulture,
            $"M {cx - r:F2},{cy:F2} A {r:F2},{r:F2} 0 1 0 {cx + r:F2},{cy:F2} A {r:F2},{r:F2} 0 1 0 {cx - r:F2},{cy:F2} Z");

    private static (double X, double Y) Rot(double x, double y, double deg, double cx = 12.0, double cy = 12.0)
    {
        double rad = deg * Math.PI / 180.0;
        double dx = x - cx, dy = y - cy;
        return (cx + dx * Math.Cos(rad) - dy * Math.Sin(rad), cy + dx * Math.Sin(rad) + dy * Math.Cos(rad));
    }

    private static string TurbineBladeOuter(double angleDeg)
    {
        // Starts cleanly outside r=2.5 hub so blades never double-blend over the hub circle.
        (double X, double Y)[] pts =
        [
            (10.8, 9.6), (9.3, 6.2), (11.4, 2.75), (15.65, 3.5), (17.55, 5.2), (15.75, 8.85), (13.65, 10.1)
        ];
        var r = pts.Select(p => Rot(p.X, p.Y, angleDeg)).ToArray();
        return string.Create(CultureInfo.InvariantCulture,
            $"M {r[0].X:F2},{r[0].Y:F2} C {r[1].X:F2},{r[1].Y:F2} {r[2].X:F2},{r[2].Y:F2} {r[3].X:F2},{r[3].Y:F2} " +
            $"C {r[4].X:F2},{r[4].Y:F2} {r[5].X:F2},{r[5].Y:F2} {r[6].X:F2},{r[6].Y:F2} A 2.50,2.50 0 0 0 {r[0].X:F2},{r[0].Y:F2} Z");
    }

    private static string ThreeBladeRotor(double cx, double cy, double innerR, double outerR)
    {
        var segs = new List<string>(3);
        for (int i = 0; i < 3; i++)
        {
            double a = i * 120.0;
            var p1 = Rot(cx, cy - innerR, a, cx, cy);
            var p2 = Rot(cx, cy - outerR, a, cx, cy);
            segs.Add(string.Create(CultureInfo.InvariantCulture, $"M {p1.X:F2},{p1.Y:F2} L {p2.X:F2},{p2.Y:F2}"));
        }
        return string.Join(" ", segs);
    }

    private static string Sparkle4(double cx, double cy, double outer, double inner) =>
        string.Create(CultureInfo.InvariantCulture,
            $"M {cx:F2},{cy - outer:F2} " +
            $"Q {cx + inner:F2},{cy - inner:F2} {cx + outer:F2},{cy:F2} " +
            $"Q {cx + inner:F2},{cy + inner:F2} {cx:F2},{cy + outer:F2} " +
            $"Q {cx - inner:F2},{cy + inner:F2} {cx - outer:F2},{cy:F2} " +
            $"Q {cx - inner:F2},{cy - inner:F2} {cx:F2},{cy - outer:F2} Z");

    private static KineticVectorLayer Stroke(string d, double w = 1.75) => new(d, HasStroke: true, HasFill: false, StrokeThickness: w);
    private static KineticVectorLayer Fill(string d) => new(d, HasStroke: false, HasFill: true, StrokeThickness: 0);
    private static KineticVectorLayer Dot(double cx, double cy, double r) => new(Circle(cx, cy, r), HasStroke: false, HasFill: true, StrokeThickness: 0, IsAccentFill: true);
    private static KineticVectorLayer Line(double x1, double y1, double x2, double y2, double w = 1.75) =>
        Stroke(string.Create(CultureInfo.InvariantCulture, $"M {x1:F2},{y1:F2} L {x2:F2},{y2:F2}"), w);

    private static KineticPartDef Part(
        string name,
        double px,
        double py,
        KineticVectorLayer[]? inactive = null,
        KineticVectorLayer[]? activeFill = null,
        KineticVectorLayer[]? activeStroke = null,
        KineticVectorLayer[]? accentOnly = null,
        KineticPose? offPose = null,
        KineticPose? onPose = null,
        KineticPartTransition? transition = null) =>
        new(name, px, py,
            inactive ?? [],
            activeFill ?? [],
            activeStroke ?? [],
            accentOnly ?? [],
            offPose ?? new KineticPose(),
            onPose ?? new KineticPose(),
            transition ?? new KineticPartTransition());

    private static KineticIconDefinition DualPart(KineticIconKind kind, params KineticPartDef[] parts) => new(kind, parts);

    private static Dictionary<KineticIconKind, KineticIconDefinition> BuildAll()
    {
        var map = new Dictionary<KineticIconKind, KineticIconDefinition>();

        // 1. NavHome — clean F0 cutout around doorway; roof gently rises, door smoothly opens upward
        const string homeBody = "M 4.6,11.1 L 10.7,5.2 Q 12.0,4.0 13.3,5.2 L 19.4,11.1 V 18.2 Q 19.4,20.5 17.1,20.5 H 6.9 Q 4.6,20.5 4.6,18.2 Z";
        const string homeRoof = "M 3.0,11.5 L 10.6,4.4 Q 12.0,3.2 13.4,4.4 L 21.0,11.5";
        const string homeDoor = "M 9.6,20.5 V 15.6 A 2.4,2.4 0 0 1 14.4,15.6 V 20.5";
        const string homeDoorCut = "M 9.6,20.5 V 15.6 A 2.4,2.4 0 0 1 14.4,15.6 V 20.5 Z";
        map[KineticIconKind.NavHome] = DualPart(KineticIconKind.NavHome,
            Part("body", 12, 12,
                inactive: [Stroke(homeBody, 1.75), Stroke(homeRoof, 1.75)],
                activeFill: [Fill($"F0 {homeBody} {homeDoorCut}")],
                activeStroke: [Stroke(homeBody, 1.95), Stroke(homeRoof, 2.05)],
                offPose: new KineticPose(Y: 0.8, ScaleX: 0.95, ScaleY: 0.95),
                onPose: new KineticPose(Y: -0.6, ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(OnDurationMs: 420, OffDurationMs: 360, BackAmplitude: 0.36)),
            Part("door", 12, 20.5,
                inactive: [Stroke(homeDoor, 1.7)],
                activeFill: [new KineticVectorLayer(homeDoorCut, HasStroke: false, HasFill: true, IsAccentFill: true)],
                activeStroke: [Stroke(homeDoor, 1.5)],
                offPose: new KineticPose(ScaleY: 0.25),
                onPose: new KineticPose(ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 35, OnDurationMs: 440, OffDurationMs: 340, BackAmplitude: 0.42)));

        // 2. NavPerformance / PerformanceGauge — closed D-contour shell, needle rests LEFT (-54°) OFF, sweeps smoothly RIGHT (+38°) ON!
        const string gaugeShell = "M 4.4,17.4 A 8.9,8.9 0 1 1 19.6,17.4 Q 18.9,18.6 17.4,18.6 H 6.6 Q 5.1,18.6 4.4,17.4 Z";
        var gaugeDef = DualPart(KineticIconKind.NavPerformance,
            Part("dial", 12, 13,
                inactive: [Stroke(gaugeShell, 1.75)],
                activeFill: [Fill(gaugeShell)],
                activeStroke: [Stroke(gaugeShell, 1.95)],
                offPose: new KineticPose(ScaleX: 0.97, ScaleY: 0.97),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(OnDurationMs: 380, OffDurationMs: 320, BackAmplitude: 0.25)),
            Part("ticks", 12, 10,
                inactive: [Line(12, 5.7, 12, 7.2, 1.5), Line(6.4, 10.4, 7.7, 11.2, 1.5), Line(17.6, 10.4, 16.3, 11.2, 1.5)],
                activeStroke: [Line(12, 5.5, 12, 7.4, 1.85), Line(6.2, 10.3, 7.8, 11.2, 1.85), Line(17.8, 10.3, 16.2, 11.2, 1.85)],
                offPose: new KineticPose(ScaleX: 0.88, ScaleY: 0.88),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 30, OnDurationMs: 380, OffDurationMs: 300, BackAmplitude: 0.35)),
            Part("needle", 12, 14.4,
                inactive: [Line(12, 14.4, 12, 7.6, 1.75), Stroke(Circle(12, 14.4, 1.8), 1.55)],
                activeStroke: [Line(12, 14.4, 12, 7.4, 2.05), Stroke(Circle(12, 14.4, 1.85), 1.7)],
                activeFill: [Dot(12, 14.4, 1.05)],
                offPose: new KineticPose(Rotation: -56),
                onPose: new KineticPose(Rotation: 40),
                transition: new KineticPartTransition(OnDurationMs: 460, OffDurationMs: 400, BackAmplitude: 0.34)));
        map[KineticIconKind.NavPerformance] = gaugeDef;
        map[KineticIconKind.PerformanceGauge] = gaugeDef with { Kind = KineticIconKind.PerformanceGauge };

        // 3. NavGpu / DecisionGpu — clean F0 shroud excluding fan holes + dual 3-blade mini-rotors coasting forward!
        string gpuCard = RoundedRect(4.4, 6.8, 16.8, 10.2, 3.0);
        const string gpuBracket = "M 2.8,6.4 Q 4.4,6.2 4.4,7.8 V 18.6";
        const string gpuPins = "M 7.8,17.0 V 18.3 Q 7.8,19.3 8.8,19.3 H 14.6 Q 15.6,19.3 15.6,18.3 V 17.0";
        string rotorL = ThreeBladeRotor(9.6, 11.9, 0.7, 2.15);
        string rotorR = ThreeBladeRotor(16.0, 11.9, 0.7, 2.15);
        string gpuFillCut = $"F0 {gpuCard} {Circle(9.6, 11.9, 2.75)} {Circle(16.0, 11.9, 2.75)}";
        var gpuDef = DualPart(KineticIconKind.NavGpu,
            Part("card", 12.8, 12,
                inactive: [Stroke(gpuBracket, 1.75), Stroke(gpuCard, 1.75), Stroke(gpuPins, 1.5), Stroke(Circle(9.6, 11.9, 2.75), 1.45), Stroke(Circle(16.0, 11.9, 2.75), 1.45)],
                activeFill: [Fill(gpuFillCut)],
                activeStroke: [Stroke(gpuBracket, 1.95), Stroke(gpuCard, 1.95), Stroke(gpuPins, 1.75), Stroke(Circle(9.6, 11.9, 2.75), 1.65), Stroke(Circle(16.0, 11.9, 2.75), 1.65)],
                offPose: new KineticPose(Y: 0.6),
                onPose: new KineticPose(Y: -0.6),
                transition: new KineticPartTransition(OnDurationMs: 380, OffDurationMs: 320, BackAmplitude: 0.28)),
            Part("fanLeft", 9.6, 11.9,
                inactive: [Stroke(rotorL, 1.35), Dot(9.6, 11.9, 0.75)],
                activeStroke: [Stroke(rotorL, 1.55)],
                activeFill: [Dot(9.6, 11.9, 0.9)],
                offPose: new KineticPose(Rotation: 0),
                onPose: new KineticPose(Rotation: 240),
                transition: new KineticPartTransition(OnDurationMs: 480, OffDurationMs: 520, BackAmplitude: 0.16, ForwardCoastOnOff: true, CoastStepDeg: 120.0, OnSpinDeg: 240.0)),
            Part("fanRight", 16.0, 11.9,
                inactive: [Stroke(rotorR, 1.35), Dot(16.0, 11.9, 0.75)],
                activeStroke: [Stroke(rotorR, 1.55)],
                activeFill: [Dot(16.0, 11.9, 0.9)],
                offPose: new KineticPose(Rotation: 0),
                onPose: new KineticPose(Rotation: 240),
                transition: new KineticPartTransition(DelayMs: 25, OnDurationMs: 480, OffDurationMs: 520, BackAmplitude: 0.16, ForwardCoastOnOff: true, CoastStepDeg: 120.0, OnSpinDeg: 240.0)));
        map[KineticIconKind.NavGpu] = gpuDef;
        map[KineticIconKind.DecisionGpu] = gpuDef with { Kind = KineticIconKind.DecisionGpu };

        // 4. NavFan & QuickStrongCooling — clean F0 turbine excluding r=2.5 hub, NO persistent loop, smooth forward deceleration coast!
        var blades = new[] { 0, 90, 180, 270 }.Select(a => TurbineBladeOuter(a)).ToArray();
        var fanDef = DualPart(KineticIconKind.NavFan,
            Part("rotor", 12, 12,
                inactive: [.. blades.Select(b => Stroke(b, 1.6)), Stroke(Circle(12, 12, 2.5), 1.6)],
                activeFill: [.. blades.Select(Fill)],
                activeStroke: [.. blades.Select(b => Stroke(b, 1.85)), Stroke(Circle(12, 12, 2.5), 1.8)],
                accentOnly: [Dot(12, 12, 1.0)],
                offPose: new KineticPose(Rotation: 0),
                onPose: new KineticPose(Rotation: 270),
                transition: new KineticPartTransition(OnDurationMs: 480, OffDurationMs: 540, BackAmplitude: 0.14, ForwardCoastOnOff: true, CoastStepDeg: 90.0, OnSpinDeg: 270.0)),
            Part("arcs", 12, 12,
                accentOnly: [Stroke("M 19.3,4.8 A 10.4,10.4 0 0 1 22.0,10.2", 1.5), Stroke("M 4.7,19.2 A 10.4,10.4 0 0 1 2.0,13.8", 1.5)],
                offPose: new KineticPose(ScaleX: 0.78, ScaleY: 0.78),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 60, OnDurationMs: 380, OffDurationMs: 320, BackAmplitude: 0.35)));
        map[KineticIconKind.NavFan] = fanDef;
        map[KineticIconKind.QuickStrongCooling] = fanDef with { Kind = KineticIconKind.QuickStrongCooling };

        // 5. NavLighting — bulb gently lifts + 5 radial rays expand smoothly
        const string bulbPath = "M 12.0,4.3 A 5.4,5.4 0 0 0 8.5,13.8 C 9.2,14.4 9.6,15.2 9.7,16.2 H 14.3 C 14.4,15.2 14.8,14.4 15.5,13.8 A 5.4,5.4 0 0 0 12.0,4.3 Z";
        map[KineticIconKind.NavLighting] = DualPart(KineticIconKind.NavLighting,
            Part("bulb", 12, 18,
                inactive: [Stroke(bulbPath, 1.75), Line(9.8, 18.5, 14.2, 18.5, 1.75), Line(10.8, 20.7, 13.2, 20.7, 1.75)],
                activeFill: [Fill(bulbPath)],
                activeStroke: [Stroke(bulbPath, 1.95), Line(9.6, 18.5, 14.4, 18.5, 1.95), Line(10.7, 20.8, 13.3, 20.8, 1.95)],
                accentOnly: [Stroke(Circle(12, 9.8, 1.6), 1.45)],
                offPose: new KineticPose(Y: 0.7, Rotation: -5),
                onPose: new KineticPose(Y: -0.5, Rotation: 0),
                transition: new KineticPartTransition(OnDurationMs: 420, OffDurationMs: 360, BackAmplitude: 0.36)),
            Part("rays", 12, 10,
                accentOnly:
                [
                    Line(12, 1.3, 12, 2.6, 1.7),
                    Line(3.8, 4.4, 4.9, 5.4, 1.7),
                    Line(20.2, 4.4, 19.1, 5.4, 1.7),
                    Line(2.8, 10.2, 4.2, 10.2, 1.7),
                    Line(21.2, 10.2, 19.8, 10.2, 1.7)
                ],
                offPose: new KineticPose(ScaleX: 0.35, ScaleY: 0.35),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 40, OnDurationMs: 420, OffDurationMs: 320, BackAmplitude: 0.44)));

        // 6. NavAutomation / QuickAdaptiveMode — twin smart 4-point sparkles rotating smoothly 0° <-> +90° + orbital arcs
        string mainSpark = Sparkle4(10.2, 13.4, 6.6, 1.55);
        string subSpark = Sparkle4(17.8, 6.2, 3.6, 0.85);
        const string orbitArc = "M 4.4,11.6 A 7.6,7.6 0 0 1 12.2,4.2";
        const string orbitArc2 = "M 19.6,12.4 A 7.6,7.6 0 0 1 11.8,19.8";
        var autoDef = DualPart(KineticIconKind.NavAutomation,
            Part("orbit", 12, 12,
                inactive: [Stroke(orbitArc, 1.4)],
                activeStroke: [Stroke(orbitArc, 1.6), Stroke(orbitArc2, 1.45)],
                offPose: new KineticPose(Rotation: 0),
                onPose: new KineticPose(Rotation: 45),
                transition: new KineticPartTransition(OnDurationMs: 460, OffDurationMs: 400, BackAmplitude: 0.25)),
            Part("mainSpark", 10.2, 13.4,
                inactive: [Stroke(mainSpark, 1.7)],
                activeFill: [Fill(mainSpark)],
                activeStroke: [Stroke(mainSpark, 1.9)],
                offPose: new KineticPose(ScaleX: 0.82, ScaleY: 0.82, Rotation: 0),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0, Rotation: 90),
                transition: new KineticPartTransition(OnDurationMs: 460, OffDurationMs: 400, BackAmplitude: 0.34)),
            Part("subSpark", 17.8, 6.2,
                inactive: [Stroke(subSpark, 1.55)],
                activeFill: [Fill(subSpark)],
                activeStroke: [Stroke(subSpark, 1.65)],
                accentOnly: [Dot(19.6, 15.6, 0.9)],
                offPose: new KineticPose(ScaleX: 0.40, ScaleY: 0.40, Rotation: 0),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0, Rotation: 90),
                transition: new KineticPartTransition(DelayMs: 45, OnDurationMs: 440, OffDurationMs: 380, BackAmplitude: 0.42)));
        map[KineticIconKind.NavAutomation] = autoDef;
        map[KineticIconKind.QuickAdaptiveMode] = autoDef with { Kind = KineticIconKind.QuickAdaptiveMode };

        // 7. NavSettings / ModeCustom — clean F0 gear excluding center hole, smooth 0° <-> +45° turn
        const string gearD =
            "M 10.8,3.2 Q 12,2.9 13.2,3.2 L 13.9,5.3 C 14.5,5.5 15.0,5.8 15.5,6.1 L 17.5,5.1 " +
            "Q 18.6,5.8 19.2,6.8 L 18.1,8.7 C 18.4,9.2 18.7,9.8 18.9,10.3 L 20.9,10.9 " +
            "Q 21.1,12 20.9,13.1 L 18.9,13.7 C 18.7,14.3 18.4,14.8 18.1,15.3 L 19.2,17.2 " +
            "Q 18.5,18.3 17.5,18.9 L 15.5,17.9 C 15.0,18.2 14.5,18.5 13.9,18.7 L 13.2,20.8 " +
            "Q 12,21.1 10.8,20.8 L 10.1,18.7 C 9.5,18.5 9.0,18.2 8.5,17.9 L 6.5,18.9 " +
            "Q 5.4,18.2 4.8,17.2 L 5.9,15.3 C 5.6,14.8 5.3,14.3 5.1,13.7 L 3.1,13.1 " +
            "Q 2.9,12 3.1,10.9 L 5.1,10.3 C 5.3,9.7 5.6,9.2 5.9,8.7 L 4.8,6.8 " +
            "Q 5.5,5.7 6.5,5.1 L 8.5,6.1 C 9.0,5.8 9.5,5.5 10.1,5.3 Z";
        var gearDef = DualPart(KineticIconKind.NavSettings,
            Part("gear", 12, 12,
                inactive: [Stroke(gearD, 1.75), Stroke(Circle(12, 12, 3.1), 1.7)],
                activeFill: [Fill($"F0 {gearD} {Circle(12, 12, 3.1)}")],
                activeStroke: [Stroke(gearD, 1.95), Stroke(Circle(12, 12, 3.1), 1.85)],
                accentOnly: [Dot(12, 12, 1.1)],
                offPose: new KineticPose(Rotation: 0),
                onPose: new KineticPose(Rotation: 90),
                transition: new KineticPartTransition(OnDurationMs: 480, OffDurationMs: 400, BackAmplitude: 0.30)));
        map[KineticIconKind.NavSettings] = gearDef;
        map[KineticIconKind.ModeCustom] = gearDef with { Kind = KineticIconKind.ModeCustom };

        // 8. ModeOffice / TargetOffice — sleek modern laptop with Standby → Active Split-View reveal
        string officeScreen = RoundedRect(2.0, 3.0, 20.0, 13.2, 2.8); // retained for MuxDiscrete & QuickDisplayOff
        string laptopLid = RoundedRect(3.4, 3.8, 17.2, 12.0, 2.2);
        string laptopScreenCut = RoundedRect(5.0, 5.4, 14.0, 8.8, 1.0);
        const string laptopBase =
            "M 2.0,17.3 H 22.0 Q 22.5,17.3 22.1,18.3 C 21.7,19.4 20.6,19.9 19.1,19.9 H 4.9 " +
            "C 3.4,19.9 2.3,19.4 1.9,18.3 Q 1.5,17.3 2.0,17.3 Z";
        var officeDef = DualPart(KineticIconKind.ModeOffice,
            Part("lid", 12, 9.8,
                inactive: [Stroke(laptopLid, 1.7)],
                activeFill: [Fill($"F0 {laptopLid} {laptopScreenCut}")],
                activeStroke: [Stroke(laptopLid, 1.9)],
                offPose: new KineticPose(Y: 0.35, ScaleX: 0.98, ScaleY: 0.98, Rotation: 0),
                onPose: new KineticPose(Y: -0.45, ScaleX: 1.0, ScaleY: 1.0, Rotation: 0),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.30)),
            Part("base", 12, 18.6,
                inactive: [Stroke(laptopBase, 1.6)],
                activeFill: [Fill(laptopBase)],
                activeStroke: [Stroke(laptopBase, 1.7)],
                offPose: new KineticPose(Y: 0.25, ScaleX: 0.97, ScaleY: 1.0, Rotation: 0),
                onPose: new KineticPose(Y: 0.0, ScaleX: 1.0, ScaleY: 1.0, Rotation: 0),
                transition: new KineticPartTransition(OnDurationMs: 380, OffDurationMs: 320, BackAmplitude: 0.26)),
            Part("standbyBar", 12, 9.8,
                inactive: [Line(8.2, 9.8, 15.8, 9.8, 1.4)],
                offPose: new KineticPose(Y: 0.35, ScaleX: 1.0, ScaleY: 1.0, Rotation: 0),
                onPose: new KineticPose(Y: -1.6, ScaleX: 0.45, ScaleY: 1.0, Rotation: 0),
                transition: new KineticPartTransition(OnDurationMs: 260, OffDurationMs: 320, BackAmplitude: 0.22)),
            Part("rail", 7.5, 9.8,
                activeStroke: [Line(7.5, 7.4, 7.5, 12.2, 1.55)],
                offPose: new KineticPose(X: -2.6, Y: 0.35, ScaleX: 1.0, ScaleY: 1.0, Rotation: 0),
                onPose: new KineticPose(X: 0.0, Y: -0.45, ScaleX: 1.0, ScaleY: 1.0, Rotation: 0),
                transition: new KineticPartTransition(DelayMs: 25, OnDurationMs: 400, OffDurationMs: 280, BackAmplitude: 0.32)),
            Part("docLines", 13.4, 9.8,
                activeStroke:
                [
                    Line(10.4, 7.4, 16.4, 7.4, 1.3),
                    Line(10.4, 9.8, 16.4, 9.8, 1.3),
                    Line(10.4, 12.2, 14.4, 12.2, 1.3),
                ],
                offPose: new KineticPose(X: 2.8, Y: 0.35, ScaleX: 1.0, ScaleY: 1.0, Rotation: 0),
                onPose: new KineticPose(X: 0.0, Y: -0.45, ScaleX: 1.0, ScaleY: 1.0, Rotation: 0),
                transition: new KineticPartTransition(DelayMs: 55, OnDurationMs: 420, OffDurationMs: 280, BackAmplitude: 0.34)));
        map[KineticIconKind.ModeOffice] = officeDef;
        map[KineticIconKind.TargetOffice] = officeDef with { Kind = KineticIconKind.TargetOffice };

        // 9. ModeGaming / TargetGame — flagship ergonomic horizontal controller with recessed F0 control wells
        const string padBody =
            "M 6.8,6.0 H 17.2 C 19.7,6.0 21.4,7.8 21.8,10.5 L 22.3,15.2 " +
            "C 22.5,17.2 21.0,18.6 19.1,18.6 C 17.6,18.6 16.5,17.6 15.7,16.2 " +
            "L 15.0,15.0 H 9.0 L 8.3,16.2 C 7.5,17.6 6.4,18.6 4.9,18.6 " +
            "C 3.0,18.6 1.5,17.2 1.7,15.2 L 2.2,10.5 C 2.6,7.8 4.3,6.0 6.8,6.0 Z";
        const string padBumpers = "M 5.6,4.5 H 8.8 M 15.2,4.5 H 18.4";
        string padFillCut = $"F0 {padBody} {Circle(7.4, 11.1, 2.75)} {Circle(16.6, 11.1, 2.75)}";
        var gamingDef = DualPart(KineticIconKind.ModeGaming,
            Part("body", 12, 12,
                inactive: [Stroke(padBody, 1.75)],
                activeFill: [Fill(padFillCut)],
                activeStroke: [Stroke(padBody, 1.95), Stroke(padBumpers, 1.45)],
                accentOnly: [Stroke(padBumpers, 1.45)],
                offPose: new KineticPose(Y: 0.5, ScaleX: 0.96, ScaleY: 0.96, Rotation: 0),
                onPose: new KineticPose(Y: -0.4, ScaleX: 1.02, ScaleY: 1.02, Rotation: 0),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.34)),
            Part("dpad", 7.4, 11.1,
                inactive: [Line(7.4, 9.1, 7.4, 13.1, 1.65), Line(5.4, 11.1, 9.4, 11.1, 1.65)],
                activeStroke: [Line(7.4, 9.1, 7.4, 13.1, 1.8), Line(5.4, 11.1, 9.4, 11.1, 1.8)],
                offPose: new KineticPose(ScaleX: 0.86, ScaleY: 0.86),
                onPose: new KineticPose(ScaleX: 1.06, ScaleY: 1.06),
                transition: new KineticPartTransition(DelayMs: 25, OnDurationMs: 380, OffDurationMs: 320, BackAmplitude: 0.38)),
            Part("btns", 16.6, 11.1,
                inactive: [Dot(16.6, 9.3, 0.85), Dot(16.6, 12.9, 0.85), Dot(14.8, 11.1, 0.85), Dot(18.4, 11.1, 0.85)],
                activeFill: [Dot(16.6, 9.3, 0.95), Dot(16.6, 12.9, 0.95), Dot(14.8, 11.1, 0.95), Dot(18.4, 11.1, 0.95)],
                offPose: new KineticPose(ScaleX: 0.80, ScaleY: 0.80),
                onPose: new KineticPose(ScaleX: 1.10, ScaleY: 1.10),
                transition: new KineticPartTransition(DelayMs: 50, OnDurationMs: 380, OffDurationMs: 320, BackAmplitude: 0.40)));
        map[KineticIconKind.ModeGaming] = gamingDef;
        map[KineticIconKind.TargetGame] = gamingDef with { Kind = KineticIconKind.TargetGame };

        // 10. ModeTurbo (Normal) — Ignite & Surge reveal (arcs & ignition spark emerge on activation)
        const string boltD = "M 12.7,3.8 L 6.3,12.2 Q 5.7,13.0 6.7,13.0 H 11.1 L 10.4,19.6 Q 10.25,20.7 11.05,19.8 L 17.7,11.6 Q 18.3,10.8 17.3,10.8 H 12.9 L 13.55,4.4 Q 13.7,3.3 12.7,3.8 Z";
        map[KineticIconKind.ModeTurbo] = DualPart(KineticIconKind.ModeTurbo,
            Part("bolt", 12, 12,
                inactive: [Stroke(boltD, 1.75)],
                activeFill: [Fill(boltD)],
                activeStroke: [Stroke(boltD, 1.95)],
                offPose: new KineticPose(Y: 0.7, Rotation: -8),
                onPose: new KineticPose(Y: -0.5, Rotation: 0),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.36)),
            Part("surgeArcs", 12, 12,
                accentOnly:
                [
                    Stroke("M 5.4,7.4 A 7.8,7.8 0 0 0 4.0,13.6", 1.5),
                    Stroke("M 18.6,16.6 A 7.8,7.8 0 0 0 20.0,10.4", 1.5)
                ],
                offPose: new KineticPose(ScaleX: 0.58, ScaleY: 0.58, Rotation: -26),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0, Rotation: 0),
                transition: new KineticPartTransition(DelayMs: 40, OnDurationMs: 420, OffDurationMs: 320, BackAmplitude: 0.38)),
            Part("spark", 18.6, 5.6,
                accentOnly: [Dot(18.6, 5.6, 0.95)],
                offPose: new KineticPose(X: -2.0, Y: 2.0, ScaleX: 0.3, ScaleY: 0.3),
                onPose: new KineticPose(X: 0, Y: 0, ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 65, OnDurationMs: 380, OffDurationMs: 280, BackAmplitude: 0.40)));

        // 10b. ModeTurboQuiet (静音狂飙) — focused bolt + quiet crescent moon + hush waves
        const string quietBoltD = "M 10.6,4.2 L 5.1,12.1 Q 4.6,12.8 5.5,12.8 H 9.1 L 8.5,18.9 Q 8.4,19.9 9.1,19.1 L 14.8,11.5 Q 15.3,10.8 14.4,10.8 H 10.8 L 11.4,4.8 Q 11.5,3.8 10.6,4.2 Z";
        const string quietMoonD = "M 19.6,10.6 A 3.5,3.5 0 1 1 16.9,4.8 A 2.8,2.8 0 0 0 19.6,10.6 Z";
        map[KineticIconKind.ModeTurboQuiet] = DualPart(KineticIconKind.ModeTurboQuiet,
            Part("bolt", 9.9, 12,
                inactive: [Stroke(quietBoltD, 1.65)],
                activeFill: [Fill(quietBoltD)],
                activeStroke: [Stroke(quietBoltD, 1.85)],
                offPose: new KineticPose(X: -0.6, Rotation: -6),
                onPose: new KineticPose(X: 0, Rotation: 0),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.34)),
            Part("quietMoon", 17.4, 8.2,
                inactive: [Stroke(quietMoonD, 1.45)],
                activeFill: [new KineticVectorLayer(quietMoonD, HasStroke: false, HasFill: true, IsAccentFill: true)],
                activeStroke: [Stroke(quietMoonD, 1.3)],
                offPose: new KineticPose(X: 1.6, Y: -0.8, ScaleX: 0.72, ScaleY: 0.72, Rotation: -24),
                onPose: new KineticPose(X: 0, Y: 0, ScaleX: 1.0, ScaleY: 1.0, Rotation: 0),
                transition: new KineticPartTransition(DelayMs: 35, OnDurationMs: 420, OffDurationMs: 320, BackAmplitude: 0.36)),
            Part("hushWave", 16.6, 16.8,
                accentOnly:
                [
                    Stroke("M 13.8,16.8 Q 16.6,15.4 19.6,16.8", 1.45),
                    Stroke("M 14.8,19.1 Q 16.6,18.2 18.6,19.1", 1.35)
                ],
                offPose: new KineticPose(X: -1.6, ScaleX: 0.65),
                onPose: new KineticPose(X: 0, ScaleX: 1.0),
                transition: new KineticPartTransition(DelayMs: 65, OnDurationMs: 400, OffDurationMs: 280, BackAmplitude: 0.36)));

        // 10c. ModeTurboExtreme (极限狂飙) — overdrive bolt + twin boost wings + afterburner sparks
        map[KineticIconKind.ModeTurboExtreme] = DualPart(KineticIconKind.ModeTurboExtreme,
            Part("bolt", 12, 12,
                inactive: [Stroke(boltD, 1.8)],
                activeFill: [Fill(boltD)],
                activeStroke: [Stroke(boltD, 2.05)],
                offPose: new KineticPose(Y: 0.8, Rotation: -10),
                onPose: new KineticPose(Y: -0.5, Rotation: 0),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.40)),
            Part("overdriveArcs", 12, 12,
                inactive:
                [
                    Stroke("M 4.7,6.6 A 8.8,8.8 0 0 0 3.3,14.6", 1.4),
                    Stroke("M 19.3,17.4 A 8.8,8.8 0 0 0 20.7,9.4", 1.4)
                ],
                activeStroke:
                [
                    Stroke("M 4.7,6.6 A 8.8,8.8 0 0 0 3.3,14.6", 1.75),
                    Stroke("M 19.3,17.4 A 8.8,8.8 0 0 0 20.7,9.4", 1.75),
                    Stroke("M 6.7,8.4 A 6.4,6.4 0 0 0 5.8,13.6", 1.35),
                    Stroke("M 17.3,15.6 A 6.4,6.4 0 0 0 18.2,10.4", 1.35)
                ],
                offPose: new KineticPose(ScaleX: 0.62, ScaleY: 0.62, Rotation: -34),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0, Rotation: 0),
                transition: new KineticPartTransition(DelayMs: 25, OnDurationMs: 420, OffDurationMs: 320, BackAmplitude: 0.40)),
            Part("afterburner", 12, 12,
                accentOnly:
                [
                    Line(17.2, 5.8, 19.8, 3.6, 1.5),
                    Line(6.8, 18.2, 4.2, 20.4, 1.5),
                    Dot(19.6, 5.8, 0.95),
                    Dot(4.4, 18.2, 0.95)
                ],
                offPose: new KineticPose(ScaleX: 0.35, ScaleY: 0.35),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 55, OnDurationMs: 400, OffDurationMs: 280, BackAmplitude: 0.44)));

        // 10d. ModeCustom1/2/3 — distinct precision 3-row slider profiles for 静音/均衡/性能 custom modes
        static KineticIconDefinition BuildCustomSliders(
            KineticIconKind kind, double k1, double k2, double k3,
            double off1, double off2, double off3, bool boostDot)
        {
            const double r = 1.8;
            const double gap = 0.85;
            double[] ys = [6.5, 12.0, 17.5];
            double[] ks = [k1, k2, k3];
            var inactiveTracks = new List<KineticVectorLayer>();
            var activeTracks = new List<KineticVectorLayer>();
            for (int i = 0; i < 3; i++)
            {
                double le = Math.Max(3.4, ks[i] - r - gap);
                double rs = Math.Min(20.6, ks[i] + r + gap);
                inactiveTracks.Add(Line(3.4, ys[i], le, ys[i], 1.45));
                inactiveTracks.Add(Line(rs, ys[i], 20.6, ys[i], 1.45));
                activeTracks.Add(Line(3.4, ys[i], le, ys[i], 1.85));
                activeTracks.Add(Line(rs, ys[i], 20.6, ys[i], 1.3));
            }
            var parts = new List<KineticPartDef>
            {
                Part("tracks", 12, 12,
                    inactive: inactiveTracks.ToArray(),
                    activeStroke: activeTracks.ToArray(),
                    offPose: new KineticPose(ScaleX: 0.96, ScaleY: 0.96),
                    onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                    transition: new KineticPartTransition(OnDurationMs: 360, OffDurationMs: 300, BackAmplitude: 0.24)),
                Part("knobTop", k1, ys[0],
                    inactive: [Stroke(Circle(k1, ys[0], r), 1.55)],
                    activeFill: [Dot(k1, ys[0], r)],
                    activeStroke: [Stroke(Circle(k1, ys[0], r), 1.55)],
                    offPose: new KineticPose(X: off1),
                    onPose: new KineticPose(X: 0),
                    transition: new KineticPartTransition(DelayMs: 0, OnDurationMs: 400, OffDurationMs: 300, BackAmplitude: 0.36)),
                Part("knobMid", k2, ys[1],
                    inactive: [Stroke(Circle(k2, ys[1], r), 1.55)],
                    activeFill: [Dot(k2, ys[1], r)],
                    activeStroke: [Stroke(Circle(k2, ys[1], r), 1.55)],
                    offPose: new KineticPose(X: off2),
                    onPose: new KineticPose(X: 0),
                    transition: new KineticPartTransition(DelayMs: 35, OnDurationMs: 420, OffDurationMs: 300, BackAmplitude: 0.36)),
                Part("knobBot", k3, ys[2],
                    inactive: [Stroke(Circle(k3, ys[2], r), 1.55)],
                    activeFill: [Dot(k3, ys[2], r)],
                    activeStroke: [Stroke(Circle(k3, ys[2], r), 1.55)],
                    offPose: new KineticPose(X: off3),
                    onPose: new KineticPose(X: 0),
                    transition: new KineticPartTransition(DelayMs: 70, OnDurationMs: 440, OffDurationMs: 300, BackAmplitude: 0.38)),
            };
            if (boostDot)
            {
                parts.Add(Part("boostDot", 20.2, 3.8,
                    accentOnly: [Dot(20.2, 3.8, 0.95)],
                    offPose: new KineticPose(X: -1.8, Y: 1.6, ScaleX: 0.3, ScaleY: 0.3),
                    onPose: new KineticPose(X: 0, Y: 0, ScaleX: 1.0, ScaleY: 1.0),
                    transition: new KineticPartTransition(DelayMs: 80, OnDurationMs: 380, OffDurationMs: 260, BackAmplitude: 0.42)));
            }
            return new KineticIconDefinition(kind, parts);
        }
        map[KineticIconKind.ModeCustom1] = BuildCustomSliders(KineticIconKind.ModeCustom1, 7.8, 9.4, 7.2, 2.6, 2.2, 2.6, boostDot: false);
        map[KineticIconKind.ModeCustom2] = BuildCustomSliders(KineticIconKind.ModeCustom2, 12.0, 14.2, 10.6, -2.4, 2.4, -2.0, boostDot: false);
        map[KineticIconKind.ModeCustom3] = BuildCustomSliders(KineticIconKind.ModeCustom3, 16.0, 16.8, 15.4, -3.0, -3.2, -2.8, boostDot: true);

        // 11. LidLogo & QuickBackplate — DIRECT simplified JiaolongWaveApp.svg hexagon + white central S-wave line!
        var hexDef = DualPart(KineticIconKind.LidLogo,
            Part("hex", 12, 12,
                inactive: [Stroke(BrandHexPath, 1.75)],
                activeFill: [Fill(BrandHexPath)],
                activeStroke: [Stroke(BrandHexPath, 2.0)],
                offPose: new KineticPose(ScaleX: 0.92, ScaleY: 0.92),
                onPose: new KineticPose(ScaleX: 1.04, ScaleY: 1.04),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.34)),
            Part("wave", 12, 12,
                inactive: [Stroke(BrandWavePath, 1.85)],
                activeStroke: [Stroke(BrandWavePath, 2.35)],
                offPose: new KineticPose(X: -1.4, ScaleY: 0.72),
                onPose: new KineticPose(X: 0.0, ScaleY: 1.05),
                transition: new KineticPartTransition(DelayMs: 30, OnDurationMs: 440, OffDurationMs: 360, BackAmplitude: 0.32)));
        map[KineticIconKind.LidLogo] = hexDef;
        map[KineticIconKind.QuickBackplate] = hexDef with { Kind = KineticIconKind.QuickBackplate };

        // 12. MuxHybrid — rear card stroke-only (NO double-alpha intersection!), front card cleanly filled
        string muxA = RoundedRect(3.2, 4.8, 11.8, 9.4, 2.6);
        string muxB = RoundedRect(9.0, 9.8, 11.8, 9.4, 2.6);
        map[KineticIconKind.MuxHybrid] = DualPart(KineticIconKind.MuxHybrid,
            Part("cardA", 9.1, 9.5,
                inactive: [Stroke(muxA, 1.7)],
                activeStroke: [Stroke(muxA, 1.9)],
                offPose: new KineticPose(X: -1.4, Y: -1.2),
                onPose: new KineticPose(X: 0, Y: 0),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.32)),
            Part("cardB", 14.9, 14.5,
                inactive: [Stroke(muxB, 1.7)],
                activeFill: [Fill(muxB)],
                activeStroke: [Stroke(muxB, 1.9)],
                offPose: new KineticPose(X: 1.4, Y: 1.2),
                onPose: new KineticPose(X: 0, Y: 0),
                transition: new KineticPartTransition(DelayMs: 25, OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.32)));

        // 13. MuxDiscrete — screen + inner direct-connect bolt rising smoothly
        const string muxBolt = "M 12.6,7.4 L 9.6,11.1 H 12.0 L 11.4,14.1 L 14.4,10.4 H 12.0 Z";
        map[KineticIconKind.MuxDiscrete] = DualPart(KineticIconKind.MuxDiscrete,
            Part("screen", 12, 12,
                inactive: [Stroke(officeScreen, 1.75), Line(8.8, 19.8, 15.2, 19.8, 1.75), Line(12, 16.8, 12, 19.8, 1.5)],
                activeFill: [Fill(officeScreen)],
                activeStroke: [Stroke(officeScreen, 1.95), Line(8.6, 19.9, 15.4, 19.9, 2.0), Line(12, 16.8, 12, 19.9, 1.9)],
                offPose: new KineticPose(ScaleX: 0.96, ScaleY: 0.96),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(OnDurationMs: 360, OffDurationMs: 300, BackAmplitude: 0.28)),
            Part("directBolt", 12, 10.7,
                inactive: [Stroke(muxBolt, 1.35)],
                activeFill: [new KineticVectorLayer(muxBolt, HasStroke: false, HasFill: true, IsAccentFill: true)],
                activeStroke: [Stroke(muxBolt, 1.15)],
                offPose: new KineticPose(Y: 1.8, ScaleX: 0.70, ScaleY: 0.70),
                onPose: new KineticPose(Y: -0.5, ScaleX: 1.06, ScaleY: 1.06),
                transition: new KineticPartTransition(DelayMs: 35, OnDurationMs: 420, OffDurationMs: 340, BackAmplitude: 0.40)));

        // 14. StrategyQuiet — serene crescent moon rocking gently + twinkling stars
        const string moonD = "M 15.4,15.6 A 6.6,6.6 0 1 1 11.2,4.4 A 5.4,5.4 0 0 0 15.4,15.6 Z";
        string starA = Sparkle4(17.8, 7.2, 2.3, 0.55);
        string starB = Sparkle4(19.4, 12.1, 1.45, 0.35);
        map[KineticIconKind.StrategyQuiet] = DualPart(KineticIconKind.StrategyQuiet,
            Part("moon", 11.5, 12.2,
                inactive: [Stroke(moonD, 1.75)],
                activeFill: [Fill(moonD)],
                activeStroke: [Stroke(moonD, 1.95)],
                offPose: new KineticPose(Rotation: -16),
                onPose: new KineticPose(Rotation: 8),
                transition: new KineticPartTransition(OnDurationMs: 440, OffDurationMs: 380, BackAmplitude: 0.32)),
            Part("stars", 18.2, 9.2,
                inactive: [Stroke(starA, 1.35)],
                activeFill: [new KineticVectorLayer(starA, HasStroke: false, HasFill: true, IsAccentFill: true), new KineticVectorLayer(starB, HasStroke: false, HasFill: true, IsAccentFill: true)],
                activeStroke: [Stroke(starA, 1.0)],
                offPose: new KineticPose(ScaleX: 0.35, ScaleY: 0.35, Rotation: -25),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0, Rotation: 0),
                transition: new KineticPartTransition(DelayMs: 40, OnDurationMs: 440, OffDurationMs: 340, BackAmplitude: 0.42)));

        // 15. StrategyBalanced — dual opposing rounded orbital arcs rotating 0° <-> +120° + equilibrium core
        const string balArcTop = "M 5.4,10.2 A 6.9,6.9 0 0 1 18.2,8.4";
        const string balHeadTop = "M 16.0,8.2 H 18.5 V 5.7";
        const string balArcBot = "M 18.6,13.8 A 6.9,6.9 0 0 1 5.8,15.6";
        const string balHeadBot = "M 8.0,15.8 H 5.5 V 18.3";
        map[KineticIconKind.StrategyBalanced] = DualPart(KineticIconKind.StrategyBalanced,
            Part("orbits", 12, 12,
                inactive: [Stroke(balArcTop, 1.7), Stroke(balHeadTop, 1.55), Stroke(balArcBot, 1.7), Stroke(balHeadBot, 1.55)],
                activeStroke: [Stroke(balArcTop, 2.0), Stroke(balHeadTop, 1.85), Stroke(balArcBot, 2.0), Stroke(balHeadBot, 1.85)],
                offPose: new KineticPose(Rotation: 0),
                onPose: new KineticPose(Rotation: 180),
                transition: new KineticPartTransition(OnDurationMs: 480, OffDurationMs: 440, BackAmplitude: 0.24)),
            Part("ring", 12, 12,
                activeFill: [Fill(Circle(12, 12, 4.4))],
                accentOnly: [Stroke(Circle(12, 12, 4.4), 1.35)],
                offPose: new KineticPose(ScaleX: 0.6, ScaleY: 0.6),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.35)),
            Part("core", 12, 12,
                inactive: [Stroke(Circle(12, 12, 2.0), 1.65)],
                activeFill: [Dot(12, 12, 2.2)],
                activeStroke: [Stroke(Circle(12, 12, 2.2), 1.4)],
                offPose: new KineticPose(ScaleX: 0.65, ScaleY: 0.65),
                onPose: new KineticPose(ScaleX: 1.08, ScaleY: 1.08),
                transition: new KineticPartTransition(DelayMs: 35, OnDurationMs: 420, OffDurationMs: 340, BackAmplitude: 0.42)));

        // 16. StrategyResponse — REDESIGNED sleek 45°-tilted rounded aerodynamic Rocket + porthole cutout + exhaust flame!
        const string rocketBody = "M 18.8,5.2 C 19.3,5.7 18.6,10.2 15.1,13.7 L 10.3,8.9 C 13.8,5.4 18.3,4.7 18.8,5.2 Z";
        const string rocketFins = "M 10.3,8.9 L 7.0,9.5 L 9.0,11.6 M 15.1,13.7 L 14.5,17.0 L 12.4,15.0";
        const string rocketTail = "M 10.3,8.9 L 15.1,13.7 L 13.0,15.8 L 8.2,11.0 Z";
        string rocketHole = Circle(14.5, 9.5, 1.5);
        const string rocketFlame = "M 8.6,12.4 C 6.2,13.4 4.8,15.8 4.4,19.6 C 8.2,19.2 10.6,17.8 11.6,15.4 Z";
        map[KineticIconKind.StrategyResponse] = DualPart(KineticIconKind.StrategyResponse,
            Part("flame", 8.8, 15.2,
                accentOnly: [Fill(rocketFlame), Stroke("M 7.8,14.4 Q 6.4,15.8 5.8,18.2", 1.5)],
                offPose: new KineticPose(X: -1.6, Y: 1.6, ScaleX: 0.25, ScaleY: 0.25),
                onPose: new KineticPose(X: 1.0, Y: -1.0, ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 40, OnDurationMs: 420, OffDurationMs: 300, BackAmplitude: 0.45)),
            Part("rocket", 13, 11,
                inactive: [Stroke(rocketBody, 1.75), Stroke(rocketFins, 1.55), Stroke(rocketTail, 1.55), Stroke(rocketHole, 1.4)],
                activeFill: [Fill($"F0 {rocketBody} {rocketHole}")],
                activeStroke: [Stroke(rocketBody, 1.95), Stroke(rocketFins, 1.8), Stroke(rocketTail, 1.75), Stroke(rocketHole, 1.55)],
                offPose: new KineticPose(X: -1.6, Y: 1.6),
                onPose: new KineticPose(X: 1.0, Y: -1.0),
                transition: new KineticPartTransition(OnDurationMs: 440, OffDurationMs: 380, BackAmplitude: 0.38)));

        // 17. DecisionCpu — chip frame + pulsing pins
        string cpuOuter = RoundedRect(6.5, 6.5, 11.0, 11.0, 3.0);
        string cpuInner = RoundedRect(9.6, 9.6, 4.8, 4.8, 1.4);
        const string cpuPins = "M 9.3,3.4 V 6.2 M 12,3.4 V 6.2 M 14.7,3.4 V 6.2 M 9.3,17.8 V 20.6 M 12,17.8 V 20.6 M 14.7,17.8 V 20.6 M 3.4,9.3 H 6.2 M 3.4,12 H 6.2 M 3.4,14.7 H 6.2 M 17.8,9.3 H 20.6 M 17.8,12 H 20.6 M 17.8,14.7 H 20.6";
        map[KineticIconKind.DecisionCpu] = DualPart(KineticIconKind.DecisionCpu,
            Part("pins", 12, 12,
                inactive: [Stroke(cpuPins, 1.45)],
                activeStroke: [Stroke(cpuPins, 1.75)],
                offPose: new KineticPose(ScaleX: 0.88, ScaleY: 0.88),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(OnDurationMs: 360, OffDurationMs: 300, BackAmplitude: 0.34)),
            Part("chip", 12, 12,
                inactive: [Stroke(cpuOuter, 1.75), Stroke(cpuInner, 1.45)],
                activeFill: [Fill($"F0 {cpuOuter} {cpuInner}")],
                activeStroke: [Stroke(cpuOuter, 1.95), Stroke(cpuInner, 1.65)],
                offPose: new KineticPose(ScaleX: 0.94, ScaleY: 0.94),
                onPose: new KineticPose(ScaleX: 1.02, ScaleY: 1.02),
                transition: new KineticPartTransition(DelayMs: 30, OnDurationMs: 380, OffDurationMs: 300, BackAmplitude: 0.35)));

        // 18. DecisionThermal — mercury rise
        const string thermoD = "M 9.6,13.3 V 5.8 A 2.4,2.4 0 0 1 14.4,5.8 V 13.3 A 4.4,4.4 0 1 1 9.6,13.3 Z";
        map[KineticIconKind.DecisionThermal] = DualPart(KineticIconKind.DecisionThermal,
            Part("shell", 12, 12,
                inactive: [Stroke(thermoD, 1.75)],
                activeFill: [Fill(thermoD)],
                activeStroke: [Stroke(thermoD, 1.95)],
                offPose: new KineticPose(ScaleX: 0.96, ScaleY: 0.96),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0)),
            Part("mercury", 12, 16.5,
                inactive: [Stroke(Circle(12, 16.5, 1.9), 1.4), Line(12, 9.2, 12, 14.6, 1.65)],
                activeFill: [Dot(12, 16.5, 2.0)],
                activeStroke: [Line(12, 7.2, 12, 15.0, 1.9)],
                offPose: new KineticPose(ScaleY: 0.55),
                onPose: new KineticPose(ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 35, OnDurationMs: 420, OffDurationMs: 340, BackAmplitude: 0.36)));

        // 19. RulesDoc — lines expand cleanly
        string docBody = RoundedRect(5.0, 3.4, 14.0, 17.2, 3.2);
        map[KineticIconKind.RulesDoc] = DualPart(KineticIconKind.RulesDoc,
            Part("sheet", 12, 12,
                inactive: [Stroke(docBody, 1.75)],
                activeFill: [Fill(docBody)],
                activeStroke: [Stroke(docBody, 1.95)],
                offPose: new KineticPose(ScaleX: 0.96, ScaleY: 0.96),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0)),
            Part("lines", 8.6, 12.0,
                inactive: [Line(8.6, 8.4, 15.4, 8.4, 1.5), Line(8.6, 12.0, 15.4, 12.0, 1.5), Line(8.6, 15.6, 12.8, 15.6, 1.5)],
                activeStroke: [Line(8.4, 8.4, 15.6, 8.4, 1.8), Line(8.4, 12.0, 15.6, 12.0, 1.8), Line(8.4, 15.6, 13.0, 15.6, 1.8)],
                offPose: new KineticPose(ScaleX: 0.65),
                onPose: new KineticPose(ScaleX: 1.0),
                transition: new KineticPartTransition(DelayMs: 30, OnDurationMs: 380, OffDurationMs: 300, BackAmplitude: 0.30)));

        // 20. QuickWifi — 3 staggered ripples expanding smoothly from bottom dot
        map[KineticIconKind.QuickWifi] = DualPart(KineticIconKind.QuickWifi,
            Part("dot", 12, 19.1,
                inactive: [Dot(12, 19.1, 1.45)],
                activeFill: [Dot(12, 19.1, 1.85)],
                offPose: new KineticPose(ScaleX: 0.85, ScaleY: 0.85),
                onPose: new KineticPose(ScaleX: 1.08, ScaleY: 1.08)),
            Part("arc1", 12, 19.1,
                inactive: [Stroke("M 9.4,16.1 A 4.0,4.0 0 0 1 14.6,16.1", 1.75)],
                activeStroke: [Stroke("M 9.2,16.0 A 4.2,4.2 0 0 1 14.8,16.0", 2.1)],
                offPose: new KineticPose(ScaleX: 0.70, ScaleY: 0.70),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 40, OnDurationMs: 380, OffDurationMs: 320, BackAmplitude: 0.35)),
            Part("arc2", 12, 19.1,
                inactive: [Stroke("M 6.4,12.7 A 8.1,8.1 0 0 1 17.6,12.7", 1.75)],
                activeStroke: [Stroke("M 6.2,12.6 A 8.3,8.3 0 0 1 17.8,12.6", 2.1)],
                offPose: new KineticPose(ScaleX: 0.70, ScaleY: 0.70),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 80, OnDurationMs: 400, OffDurationMs: 320, BackAmplitude: 0.35)),
            Part("arc3", 12, 19.1,
                inactive: [Stroke("M 3.2,9.1 A 12.7,12.7 0 0 1 20.8,9.1", 1.75)],
                activeStroke: [Stroke("M 3.0,9.0 A 13.0,13.0 0 0 1 21.0,9.0", 2.1)],
                offPose: new KineticPose(ScaleX: 0.70, ScaleY: 0.70),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 120, OnDurationMs: 420, OffDurationMs: 320, BackAmplitude: 0.35)));

        // 21. QuickBluetooth — rune tilts + halo expands cleanly
        const string btPath = "M 7.1,7.7 L 16.8,16.3 L 12.0,20.6 V 3.4 L 16.8,7.7 L 7.1,16.3";
        map[KineticIconKind.QuickBluetooth] = DualPart(KineticIconKind.QuickBluetooth,
            Part("halo", 12, 12,
                activeFill: [Fill(Circle(12, 12, 9.2))],
                accentOnly: [Stroke(Circle(12, 12, 9.2), 1.45)],
                offPose: new KineticPose(ScaleX: 0.55, ScaleY: 0.55),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 320, BackAmplitude: 0.35)),
            Part("rune", 12, 12,
                inactive: [Stroke(btPath, 1.75)],
                activeStroke: [Stroke(btPath, 2.0)],
                offPose: new KineticPose(ScaleX: 0.90, ScaleY: 0.90, Rotation: 0),
                onPose: new KineticPose(ScaleX: 1.04, ScaleY: 1.04, Rotation: 0),
                transition: new KineticPartTransition(DelayMs: 25, OnDurationMs: 420, OffDurationMs: 340, BackAmplitude: 0.40)));

        // 22. QuickTouchpad — crisp click press-settle
        string tpBody = RoundedRect(3.2, 5.0, 17.6, 14.0, 3.4);
        map[KineticIconKind.QuickTouchpad] = DualPart(KineticIconKind.QuickTouchpad,
            Part("pad", 12, 12,
                inactive: [Stroke(tpBody, 1.75), Line(3.6, 14.2, 20.4, 14.2, 1.5), Line(12.0, 14.2, 12.0, 18.8, 1.5)],
                activeFill: [Fill(tpBody)],
                activeStroke: [Stroke(tpBody, 1.95), Line(3.6, 14.2, 20.4, 14.2, 1.75), Line(12.0, 14.2, 12.0, 18.8, 1.75)],
                offPose: new KineticPose(Y: 1.0, ScaleX: 0.88, ScaleY: 0.88),
                onPose: new KineticPose(Y: -0.5, ScaleX: 1.04, ScaleY: 1.04),
                transition: new KineticPartTransition(OnDurationMs: 380, OffDurationMs: 320, BackAmplitude: 0.42)));

        // 23. QuickFn — keycap depress & rise
        string fnBody = RoundedRect(3.4, 5.2, 17.2, 13.6, 3.8);
        const string fnGlyph = "M 7.5,15.2 V 9.8 Q 7.5,9.0 8.3,9.0 H 11.1 M 7.5,12.2 H 10.2 M 13.4,15.2 V 10.8 A 1.7,1.7 0 0 1 16.8,10.8 V 15.2";
        map[KineticIconKind.QuickFn] = DualPart(KineticIconKind.QuickFn,
            Part("key", 12, 12,
                inactive: [Stroke(fnBody, 1.75), Stroke(fnGlyph, 1.7)],
                activeFill: [Fill(fnBody)],
                activeStroke: [Stroke(fnBody, 1.95), Stroke(fnGlyph, 1.9)],
                offPose: new KineticPose(Y: -1.2, ScaleX: 0.90, ScaleY: 0.90),
                onPose: new KineticPose(Y: 0.8, ScaleX: 1.04, ScaleY: 1.04),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.42)));

        // 24. QuickNumLock — keycap depress & rise
        string numBody = RoundedRect(4.0, 4.0, 16.0, 16.0, 4.2);
        const string numGlyph = "M 10.2,10.0 L 11.8,8.4 Q 12.3,7.9 12.3,8.6 V 16.0 M 9.8,16.0 H 14.8";
        map[KineticIconKind.QuickNumLock] = DualPart(KineticIconKind.QuickNumLock,
            Part("key", 12, 12,
                inactive: [Stroke(numBody, 1.75), Stroke(numGlyph, 1.75)],
                activeFill: [Fill(numBody)],
                activeStroke: [Stroke(numBody, 1.95), Stroke(numGlyph, 1.95)],
                offPose: new KineticPose(Y: -1.2, ScaleX: 0.90, ScaleY: 0.90),
                onPose: new KineticPose(Y: 0.8, ScaleX: 1.04, ScaleY: 1.04),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.42)));

        // 25. QuickCapsLock — arrow smoothly glides up & underline expands
        const string capsArrow = "M 11.1,4.8 Q 12.0,3.85 12.9,4.8 L 18.6,10.8 Q 19.4,11.7 18.1,11.7 H 15.2 V 14.5 Q 15.2,15.8 13.9,15.8 H 10.1 Q 8.8,15.8 8.8,14.5 V 11.7 H 5.9 Q 4.6,11.7 5.4,10.8 Z";
        map[KineticIconKind.QuickCapsLock] = DualPart(KineticIconKind.QuickCapsLock,
            Part("arrow", 12, 11,
                inactive: [Stroke(capsArrow, 1.75)],
                activeFill: [Fill(capsArrow)],
                activeStroke: [Stroke(capsArrow, 1.95)],
                offPose: new KineticPose(Y: 2.0),
                onPose: new KineticPose(Y: -0.8),
                transition: new KineticPartTransition(OnDurationMs: 410, OffDurationMs: 340, BackAmplitude: 0.42)),
            Part("bar", 12, 19.3,
                inactive: [Line(9.0, 19.3, 15.0, 19.3, 1.75)],
                activeStroke: [Line(8.3, 19.3, 15.7, 19.3, 2.3)],
                offPose: new KineticPose(ScaleX: 0.35),
                onPose: new KineticPose(ScaleX: 1.0),
                transition: new KineticPartTransition(DelayMs: 30, OnDurationMs: 400, OffDurationMs: 320, BackAmplitude: 0.35)));

        // 26. QuickWinKey — 4 rounded panes stagger-pop smoothly
        map[KineticIconKind.QuickWinKey] = DualPart(KineticIconKind.QuickWinKey,
            Part("p1", 7.5, 7.5, inactive: [Stroke(RoundedRect(4.0, 4.0, 7.0, 7.0, 2.1), 1.65)], activeFill: [Fill(RoundedRect(4.0, 4.0, 7.0, 7.0, 2.1))], activeStroke: [Stroke(RoundedRect(4.0, 4.0, 7.0, 7.0, 2.1), 1.8)], offPose: new KineticPose(X: -1.1, Y: -1.1, ScaleX: 0.84, ScaleY: 0.84), onPose: new KineticPose(X: 0, Y: 0, ScaleX: 1.04, ScaleY: 1.04), transition: new KineticPartTransition(DelayMs: 0, OnDurationMs: 360, OffDurationMs: 300, BackAmplitude: 0.42)),
            Part("p2", 16.5, 7.5, inactive: [Stroke(RoundedRect(13.0, 4.0, 7.0, 7.0, 2.1), 1.65)], activeFill: [Fill(RoundedRect(13.0, 4.0, 7.0, 7.0, 2.1))], activeStroke: [Stroke(RoundedRect(13.0, 4.0, 7.0, 7.0, 2.1), 1.8)], offPose: new KineticPose(X: 1.1, Y: -1.1, ScaleX: 0.84, ScaleY: 0.84), onPose: new KineticPose(X: 0, Y: 0, ScaleX: 1.04, ScaleY: 1.04), transition: new KineticPartTransition(DelayMs: 30, OnDurationMs: 360, OffDurationMs: 300, BackAmplitude: 0.42)),
            Part("p3", 7.5, 16.5, inactive: [Stroke(RoundedRect(4.0, 13.0, 7.0, 7.0, 2.1), 1.65)], activeFill: [Fill(RoundedRect(4.0, 13.0, 7.0, 7.0, 2.1))], activeStroke: [Stroke(RoundedRect(4.0, 13.0, 7.0, 7.0, 2.1), 1.8)], offPose: new KineticPose(X: -1.1, Y: 1.1, ScaleX: 0.84, ScaleY: 0.84), onPose: new KineticPose(X: 0, Y: 0, ScaleX: 1.04, ScaleY: 1.04), transition: new KineticPartTransition(DelayMs: 60, OnDurationMs: 360, OffDurationMs: 300, BackAmplitude: 0.42)),
            Part("p4", 16.5, 16.5, inactive: [Stroke(RoundedRect(13.0, 13.0, 7.0, 7.0, 2.1), 1.65)], activeFill: [Fill(RoundedRect(13.0, 13.0, 7.0, 7.0, 2.1))], activeStroke: [Stroke(RoundedRect(13.0, 13.0, 7.0, 7.0, 2.1), 1.8)], offPose: new KineticPose(X: 1.1, Y: 1.1, ScaleX: 0.84, ScaleY: 0.84), onPose: new KineticPose(X: 0, Y: 0, ScaleX: 1.04, ScaleY: 1.04), transition: new KineticPartTransition(DelayMs: 90, OnDurationMs: 360, OffDurationMs: 300, BackAmplitude: 0.42)));

        // 27. QuickOsd — monitor with unmistakable pop-up / dismiss OSD toast pill & 'OSD' letters
        string osdScreen = RoundedRect(2.0, 3.2, 20.0, 13.2, 2.8);
        string osdToastPill = RoundedRect(3.5, 6.0, 17.0, 7.6, 2.2);
        string letterO = RoundedRect(4.8, 7.4, 3.6, 4.8, 1.8);
        const string letterS = "M 13.5,8.2 C 13.1,7.5 12.5,7.4 11.8,7.4 C 10.6,7.4 10.0,7.9 10.0,8.6 C 10.0,9.3 10.6,9.7 11.9,9.9 C 13.2,10.1 13.8,10.5 13.8,11.2 C 13.8,11.9 13.1,12.2 11.9,12.2 C 11.0,12.2 10.3,11.9 9.9,11.4";
        const string letterD = "M 15.6,7.4 H 17.2 C 18.6,7.4 19.3,8.4 19.3,9.8 C 19.3,11.2 18.6,12.2 17.2,12.2 H 15.6 Z";
        map[KineticIconKind.QuickOsd] = DualPart(KineticIconKind.QuickOsd,
            Part("screen", 12, 12,
                inactive: [Stroke(osdScreen, 1.7), Line(8.4, 20.2, 15.6, 20.2, 1.85), Line(12.0, 16.4, 12.0, 20.2, 1.8)],
                activeStroke: [Stroke(osdScreen, 1.95), Line(8.4, 20.2, 15.6, 20.2, 2.0), Line(12.0, 16.4, 12.0, 20.2, 1.95)],
                offPose: new KineticPose(ScaleX: 0.96, ScaleY: 0.96),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0)),
            Part("osdToastFrame", 12, 9.8,
                accentOnly: [Fill(osdToastPill), Stroke(osdToastPill, 1.3)],
                offPose: new KineticPose(Y: 3.8, ScaleX: 0.42, ScaleY: 0.42),
                onPose: new KineticPose(Y: -0.3, ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 25, OnDurationMs: 440, OffDurationMs: 320, BackAmplitude: 0.46)),
            Part("osdLetters", 12, 9.8,
                inactive: [Stroke(letterO, 1.3), Stroke(letterS, 1.3), Stroke(letterD, 1.3)],
                activeStroke: [Stroke(letterO, 1.6), Stroke(letterS, 1.6), Stroke(letterD, 1.6)],
                offPose: new KineticPose(Y: 3.4, ScaleX: 0.58, ScaleY: 0.58),
                onPose: new KineticPose(Y: -0.3, ScaleX: 1.04, ScaleY: 1.04),
                transition: new KineticPartTransition(DelayMs: 45, OnDurationMs: 440, OffDurationMs: 320, BackAmplitude: 0.48)));

        // 28. QuickRefreshRate — dramatic mechanical drum-roll '60' <-> '240' + expanding speed underline
        string rrBadge = RoundedRect(2.0, 4.0, 20.0, 16.0, 3.6);
        const string digit6 = "M 10.5,8.2 C 10.0,7.5 9.2,7.3 8.3,7.5 C 6.9,7.8 6.3,9.2 6.3,11.2 C 6.3,13.2 7.2,14.5 8.8,14.5 C 10.1,14.5 11.0,13.6 11.0,12.4 C 11.0,11.1 10.1,10.3 8.8,10.3 C 7.6,10.3 6.7,11.0 6.4,11.9";
        string digit0Off = RoundedRect(13.0, 7.5, 4.6, 7.0, 2.3);
        const string digit2 = "M 4.4,8.9 C 4.4,7.9 5.3,7.3 6.4,7.3 C 7.5,7.3 8.3,8.0 8.3,8.9 C 8.3,9.9 7.5,10.6 6.2,11.6 L 4.4,13.8 H 8.5";
        const string digit4 = "M 13.1,13.8 V 7.3 L 9.8,11.8 H 14.0";
        string digit0On = RoundedRect(15.5, 7.4, 4.0, 6.4, 2.0);
        map[KineticIconKind.QuickRefreshRate] = DualPart(KineticIconKind.QuickRefreshRate,
            Part("frame", 12, 12,
                inactive: [Stroke(rrBadge, 1.75)],
                activeFill: [Fill(rrBadge)],
                activeStroke: [Stroke(rrBadge, 1.95)],
                offPose: new KineticPose(ScaleX: 0.94, ScaleY: 0.94),
                onPose: new KineticPose(ScaleX: 1.02, ScaleY: 1.02)),
            Part("speedBar", 12, 17.2,
                accentOnly: [Line(6.2, 17.2, 17.8, 17.2, 1.55)],
                offPose: new KineticPose(ScaleX: 0.12, ScaleY: 1.0),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 75, OnDurationMs: 380, OffDurationMs: 260, BackAmplitude: 0.35)),
            Part("rate60", 12, 11.4,
                inactive: [Stroke(digit6, 1.55), Stroke(digit0Off, 1.55)],
                offPose: new KineticPose(Y: 0, ScaleX: 1.0, ScaleY: 1.0),
                onPose: new KineticPose(Y: 5.4, ScaleX: 0.48, ScaleY: 0.42),
                transition: new KineticPartTransition(OnDurationMs: 260, OffDurationMs: 420, BackAmplitude: 0.28)),
            Part("rate240", 12, 10.6,
                activeStroke: [Stroke(digit2, 1.55), Stroke(digit4, 1.55), Stroke(digit0On, 1.55)],
                offPose: new KineticPose(Y: -5.4, ScaleX: 0.48, ScaleY: 0.42),
                onPose: new KineticPose(Y: 0, ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 65, OnDurationMs: 440, OffDurationMs: 260, BackAmplitude: 0.46)));

        // 29. QuickKeyboardBacklight — keyboard + 3 rays smoothly blooming upward
        string kbBody = RoundedRect(3.0, 10.4, 18.0, 9.4, 3.0);
        const string kbKeys = "M 6.8,13.7 H 7.6 M 10.3,13.7 H 11.1 M 13.8,13.7 H 14.6 M 17.0,13.7 H 17.6 M 8.0,16.8 H 16.0";
        map[KineticIconKind.QuickKeyboardBacklight] = DualPart(KineticIconKind.QuickKeyboardBacklight,
            Part("kb", 12, 15,
                inactive: [Stroke(kbBody, 1.75), Stroke(kbKeys, 1.5)],
                activeFill: [Fill(kbBody)],
                activeStroke: [Stroke(kbBody, 1.95), Stroke(kbKeys, 1.75)],
                offPose: new KineticPose(Y: 0.3),
                onPose: new KineticPose(Y: -0.2)),
            Part("rays", 12, 7.6,
                inactive: [Line(6.8, 5.6, 8.4, 7.7, 1.5), Line(12.0, 4.0, 12.0, 6.8, 1.5), Line(17.2, 5.6, 15.6, 7.7, 1.5)],
                activeStroke: [Line(6.4, 5.0, 8.3, 7.6, 1.9), Line(12.0, 3.4, 12.0, 6.8, 1.9), Line(17.6, 5.0, 15.7, 7.6, 1.9)],
                offPose: new KineticPose(Y: 2.0, ScaleY: 0.35),
                onPose: new KineticPose(Y: -0.5, ScaleY: 1.1),
                transition: new KineticPartTransition(DelayMs: 30, OnDurationMs: 410, OffDurationMs: 320, BackAmplitude: 0.42)));

        // 30. QuickSystemMute — speaker settles left + cross pops crisp
        const string spkBody = "M 4.6,9.3 H 7.3 L 10.9,6.0 Q 12.2,4.8 12.2,6.6 V 17.4 Q 12.2,19.2 10.9,18.0 L 7.3,14.7 H 4.6 Q 3.0,14.7 3.0,13.1 V 10.9 Q 3.0,9.3 4.6,9.3 Z";
        map[KineticIconKind.QuickSystemMute] = DualPart(KineticIconKind.QuickSystemMute,
            Part("spk", 8, 12,
                inactive: [Stroke(spkBody, 1.75)],
                activeFill: [Fill(spkBody)],
                activeStroke: [Stroke(spkBody, 1.95)],
                offPose: new KineticPose(X: 0.5),
                onPose: new KineticPose(X: -0.5)),
            Part("x", 18.1, 12,
                inactive: [Line(15.8, 9.6, 20.4, 14.4, 1.75), Line(20.4, 9.6, 15.8, 14.4, 1.75)],
                activeStroke: [Line(15.6, 9.4, 20.6, 14.6, 2.1), Line(20.6, 9.4, 15.6, 14.6, 2.1)],
                offPose: new KineticPose(ScaleX: 0.55, ScaleY: 0.55, Rotation: -90),
                onPose: new KineticPose(ScaleX: 1.08, ScaleY: 1.08, Rotation: 0),
                transition: new KineticPartTransition(DelayMs: 30, OnDurationMs: 380, OffDurationMs: 320, BackAmplitude: 0.42)));

        // 31. QuickMicrophoneMute — strictly vertical upright mic in BOTH states; slash appears only when muted
        string micBody = RoundedRect(9.2, 3.4, 5.6, 9.6, 2.8);
        const string micStand = "M 6.2,11.2 A 5.8,5.8 0 0 0 17.8,11.2 M 12.0,17.0 V 20.4 M 9.0,20.4 H 15.0";
        map[KineticIconKind.QuickMicrophoneMute] = DualPart(KineticIconKind.QuickMicrophoneMute,
            Part("mic", 12, 12,
                inactive: [Stroke(micBody, 1.75), Stroke(micStand, 1.75)],
                activeFill: [Fill(micBody)],
                activeStroke: [Stroke(micBody, 1.95), Stroke(micStand, 1.95)],
                offPose: new KineticPose(Y: 0.2, ScaleX: 0.96, ScaleY: 0.96, Rotation: 0),
                onPose: new KineticPose(Y: -0.3, ScaleX: 1.0, ScaleY: 1.0, Rotation: 0)),
            Part("slash", 12, 12,
                accentOnly: [Line(4.5, 4.5, 19.5, 19.5, 2.05)],
                offPose: new KineticPose(ScaleX: 0.05, ScaleY: 0.05),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0),
                transition: new KineticPartTransition(DelayMs: 30, OnDurationMs: 380, OffDurationMs: 280, BackAmplitude: 0.34)));

        // 32. QuickKeepAwake — sun smoothly rotates 0° <-> +90° & rays bloom
        var sunRays = Enumerable.Range(0, 8).Select(i =>
        {
            var p1 = Rot(12, 2.9, i * 45.0);
            var p2 = Rot(12, 5.1, i * 45.0);
            return Line(p1.X, p1.Y, p2.X, p2.Y, 1.65);
        }).ToArray();
        map[KineticIconKind.QuickKeepAwake] = DualPart(KineticIconKind.QuickKeepAwake,
            Part("core", 12, 12,
                inactive: [Stroke(Circle(12, 12, 4.0), 1.75)],
                activeFill: [Fill(Circle(12, 12, 4.3))],
                activeStroke: [Stroke(Circle(12, 12, 4.3), 1.95)],
                offPose: new KineticPose(ScaleX: 0.88, ScaleY: 0.88),
                onPose: new KineticPose(ScaleX: 1.04, ScaleY: 1.04)),
            Part("rays", 12, 12,
                inactive: sunRays,
                activeStroke: sunRays,
                offPose: new KineticPose(Rotation: 0, ScaleX: 0.76, ScaleY: 0.76),
                onPose: new KineticPose(Rotation: 90, ScaleX: 1.04, ScaleY: 1.04),
                transition: new KineticPartTransition(OnDurationMs: 440, OffDurationMs: 380, BackAmplitude: 0.30)));

        // 33. QuickAlwaysOnTop — front window smoothly lifts up-right while back window tucks down-left
        const string backWin = "M 9.0,8.2 V 6.2 A 2.8,2.8 0 0 1 11.8,3.4 H 17.8 A 2.8,2.8 0 0 1 20.6,6.2 V 12.2 A 2.8,2.8 0 0 1 17.8,15.0 H 15.8";
        string frontWin = RoundedRect(3.4, 8.2, 12.4, 12.4, 3.2);
        const string upArrow = "M 9.6,17.1 V 11.6 M 7.3,13.9 L 9.6,11.6 L 11.9,13.9";
        map[KineticIconKind.QuickAlwaysOnTop] = DualPart(KineticIconKind.QuickAlwaysOnTop,
            Part("back", 14.8, 9.2,
                inactive: [Stroke(backWin, 1.5)],
                activeStroke: [Stroke(backWin, 1.8)],
                offPose: new KineticPose(X: 0.6, Y: 0.6),
                onPose: new KineticPose(X: -0.3, Y: -0.3)),
            Part("front", 9.6, 14.4,
                inactive: [Stroke(frontWin, 1.75), Stroke(upArrow, 1.5)],
                activeFill: [Fill(frontWin)],
                activeStroke: [Stroke(frontWin, 1.95), Stroke(upArrow, 1.85)],
                offPose: new KineticPose(X: -1.2, Y: 1.6),
                onPose: new KineticPose(X: 0.6, Y: -1.0),
                transition: new KineticPartTransition(DelayMs: 30, OnDurationMs: 420, OffDurationMs: 340, BackAmplitude: 0.36)));

        // 34. QuickDisplayOff — moon rocks cleanly inside screen with F0 cutout
        const string smallMoon = "M 13.2,8.0 A 3.0,3.0 0 1 0 15.3,12.9 A 2.5,2.5 0 1 1 13.2,8.0 Z";
        map[KineticIconKind.QuickDisplayOff] = DualPart(KineticIconKind.QuickDisplayOff,
            Part("screen", 12, 12,
                inactive: [Stroke(officeScreen, 1.75), Line(8.8, 19.8, 15.2, 19.8, 1.75), Line(12, 16.8, 12, 19.8, 1.5)],
                activeFill: [Fill($"F0 {officeScreen} {smallMoon}")],
                activeStroke: [Stroke(officeScreen, 1.95), Line(8.6, 19.9, 15.4, 19.9, 2.0), Line(12, 16.8, 12, 19.9, 1.9)],
                offPose: new KineticPose(ScaleX: 0.96, ScaleY: 0.96),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0)),
            Part("moon", 12, 10.6,
                inactive: [Stroke(smallMoon, 1.45)],
                activeFill: [new KineticVectorLayer(smallMoon, HasStroke: false, HasFill: true, IsAccentFill: true)],
                offPose: new KineticPose(Rotation: -24),
                onPose: new KineticPose(Rotation: 16),
                transition: new KineticPartTransition(DelayMs: 25, OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.36)));

        // 35. QuickScreenshot — viewfinder corners gently squeeze in while lens pops
        const string corners = "M 4.0,8.5 V 6.8 A 2.8,2.8 0 0 1 6.8,4.0 H 8.5 M 15.5,4.0 H 17.2 A 2.8,2.8 0 0 1 20.0,6.8 V 8.5 M 20.0,15.5 V 17.2 A 2.8,2.8 0 0 1 17.2,20.0 H 15.5 M 8.5,20.0 H 6.8 A 2.8,2.8 0 0 1 4.0,17.2 V 15.5";
        map[KineticIconKind.QuickScreenshot] = DualPart(KineticIconKind.QuickScreenshot,
            Part("frame", 12, 12,
                inactive: [Stroke(corners, 1.75)],
                activeStroke: [Stroke(corners, 2.0)],
                offPose: new KineticPose(ScaleX: 1.10, ScaleY: 1.10),
                onPose: new KineticPose(ScaleX: 0.92, ScaleY: 0.92),
                transition: new KineticPartTransition(OnDurationMs: 360, OffDurationMs: 320, BackAmplitude: 0.38)),
            Part("lens", 12, 12,
                inactive: [Stroke(Circle(12, 12, 3.4), 1.75)],
                activeFill: [Fill(Circle(12, 12, 3.5))],
                activeStroke: [Stroke(Circle(12, 12, 3.5), 1.95)],
                offPose: new KineticPose(ScaleX: 0.70, ScaleY: 0.70),
                onPose: new KineticPose(ScaleX: 1.14, ScaleY: 1.14),
                transition: new KineticPartTransition(DelayMs: 25, OnDurationMs: 380, OffDurationMs: 320, BackAmplitude: 0.42)));

        // 36. QuickLockScreen — shackle cleanly drops from raised (-2.4) into locked (0)
        string lockBody = RoundedRect(4.8, 10.2, 14.4, 10.2, 3.4);
        const string shackle = "M 8.1,10.2 V 7.8 A 3.9,3.9 0 0 1 15.9,7.8 V 10.2";
        map[KineticIconKind.QuickLockScreen] = DualPart(KineticIconKind.QuickLockScreen,
            Part("shackle", 12, 10,
                inactive: [Stroke(shackle, 1.75)],
                activeStroke: [Stroke(shackle, 2.0)],
                offPose: new KineticPose(Y: -2.4),
                onPose: new KineticPose(Y: 0.0),
                transition: new KineticPartTransition(OnDurationMs: 400, OffDurationMs: 340, BackAmplitude: 0.40)),
            Part("body", 12, 15.3,
                inactive: [Stroke(lockBody, 1.75), Dot(12, 14.6, 1.3), Line(12, 15.8, 12, 17.4, 1.5)],
                activeFill: [Fill($"F0 {lockBody} {Circle(12, 14.6, 1.45)}")],
                activeStroke: [Stroke(lockBody, 1.95), Line(12, 15.6, 12, 17.6, 1.8)],
                offPose: new KineticPose(ScaleX: 0.96, ScaleY: 0.96),
                onPose: new KineticPose(ScaleX: 1.0, ScaleY: 1.0)));

        return map;
    }
}

public sealed class KineticIcon : UserControl
{
    public static readonly DependencyProperty IconKindProperty = DependencyProperty.Register(
        nameof(IconKind), typeof(KineticIconKind), typeof(KineticIcon),
        new PropertyMetadata(KineticIconKind.NavHome, OnIconKindChanged));

    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive), typeof(bool), typeof(KineticIcon),
        new PropertyMetadata(false, OnIsActiveChanged));

    public static readonly DependencyProperty IsLightThemeProperty = DependencyProperty.Register(
        nameof(IsLightTheme), typeof(bool), typeof(KineticIcon),
        new PropertyMetadata(false, OnIsLightThemeChanged));

    private readonly Canvas rootCanvas = new() { Width = 24, Height = 24 };
    private readonly SolidColorBrush inactiveStrokeBrush = new();
    private readonly SolidColorBrush activeStrokeBrush = new();
    private readonly SolidColorBrush activeFillBrush = new();
    private readonly SolidColorBrush accentFillBrush = new();
    private readonly List<PartRuntime> parts = [];
    private Storyboard? activeStoryboard;
    private Storyboard? pulseStoryboard;
    private bool currentActive;
    private bool updatingIsActiveProperty;
    private bool hasBuilt;

    public KineticIconKind IconKind
    {
        get => (KineticIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public bool IsLightTheme
    {
        get => (bool)GetValue(IsLightThemeProperty);
        set => SetValue(IsLightThemeProperty, value);
    }

    public KineticIcon()
    {
        IsTabStop = false;
        IsHitTestVisible = false;
        Content = new Viewbox { Stretch = Stretch.Uniform, Child = rootCanvas };
        UpdateBrushes();
        Rebuild();
        Unloaded += (_, _) => StopAllStoryboards();
    }

    public static KineticIconKind FromQuickSetting(QuickSettingKind kind) => kind switch
    {
        QuickSettingKind.Wifi => KineticIconKind.QuickWifi,
        QuickSettingKind.Bluetooth => KineticIconKind.QuickBluetooth,
        QuickSettingKind.Touchpad or QuickSettingKind.TouchpadLock => KineticIconKind.QuickTouchpad,
        QuickSettingKind.FnLock or QuickSettingKind.Fn => KineticIconKind.QuickFn,
        QuickSettingKind.LidLogo => KineticIconKind.QuickBackplate,
        QuickSettingKind.StrongCooling => KineticIconKind.QuickStrongCooling,
        QuickSettingKind.NumLock => KineticIconKind.QuickNumLock,
        QuickSettingKind.CapsLock => KineticIconKind.QuickCapsLock,
        QuickSettingKind.WinKey => KineticIconKind.QuickWinKey,
        QuickSettingKind.Osd => KineticIconKind.QuickOsd,
        QuickSettingKind.RefreshRate => KineticIconKind.QuickRefreshRate,
        QuickSettingKind.AdaptiveMode => KineticIconKind.QuickAdaptiveMode,
        QuickSettingKind.KeyboardBacklight => KineticIconKind.QuickKeyboardBacklight,
        QuickSettingKind.SystemMute => KineticIconKind.QuickSystemMute,
        QuickSettingKind.MicrophoneMute => KineticIconKind.QuickMicrophoneMute,
        QuickSettingKind.KeepAwake => KineticIconKind.QuickKeepAwake,
        QuickSettingKind.AlwaysOnTop => KineticIconKind.QuickAlwaysOnTop,
        QuickSettingKind.DisplayOff => KineticIconKind.QuickDisplayOff,
        QuickSettingKind.Screenshot => KineticIconKind.QuickScreenshot,
        QuickSettingKind.LockScreen => KineticIconKind.QuickLockScreen,
        _ => KineticIconKind.QuickWifi,
    };

    public static KineticIconKind FromAutomationIconKey(string? key) => key switch
    {
        "StrategyQuiet" => KineticIconKind.StrategyQuiet,
        "StrategyBalanced" => KineticIconKind.StrategyBalanced,
        "StrategyResponse" => KineticIconKind.StrategyResponse,
        "TargetOffice" => KineticIconKind.TargetOffice,
        "TargetGame" => KineticIconKind.TargetGame,
        "TargetTurbo" or "PerformanceGauge" => KineticIconKind.PerformanceGauge,
        "DecisionCpu" => KineticIconKind.DecisionCpu,
        "DecisionGpu" => KineticIconKind.DecisionGpu,
        "DecisionThermal" => KineticIconKind.DecisionThermal,
        "RulesDocument" or "RulesDoc" => KineticIconKind.RulesDoc,
        _ => KineticIconKind.StrategyBalanced,
    };

    public void TransitionToKind(KineticIconKind nextKind, bool active, bool animate, bool reducedMotion)
    {
        if (IconKind == nextKind)
        {
            SetActive(active, animate, reducedMotion);
            return;
        }
        bool shouldReduce = reducedMotion || MotionSpringHelper.ShouldReduceMotion(reducedMotion);
        currentActive = !animate || shouldReduce ? active : false;
        SetValue(IconKindProperty, nextKind);
        if (animate && !shouldReduce && active)
            SetActive(true, animate: true, reducedMotion: false);
        else
            SetActive(active, animate: false, reducedMotion: shouldReduce);
    }

    private static void OnIconKindChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is KineticIcon icon) icon.Rebuild();
    }

    private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is KineticIcon icon && !icon.updatingIsActiveProperty)
            icon.SetActive((bool)e.NewValue, animate: icon.IsLoaded, reducedMotion: false);
    }

    private static void OnIsLightThemeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is KineticIcon icon) icon.UpdateBrushes();
    }

    private void UpdateBrushes()
    {
        if (IsLightTheme)
        {
            inactiveStrokeBrush.Color = Color.FromArgb(0xFF, 0x2A, 0x34, 0x46);
            activeStrokeBrush.Color = Color.FromArgb(0xFF, 0x0F, 0x17, 0x2A);
            activeFillBrush.Color = Color.FromArgb(0x28, 0x0F, 0x17, 0x2A);
            accentFillBrush.Color = Color.FromArgb(0xFF, 0x0F, 0x17, 0x2A);
        }
        else
        {
            inactiveStrokeBrush.Color = Color.FromArgb(0xFF, 0xC8, 0xD4, 0xE6);
            activeStrokeBrush.Color = Colors.White;
            activeFillBrush.Color = Color.FromArgb(0x38, 0xFF, 0xFF, 0xFF);
            accentFillBrush.Color = Colors.White;
        }
    }

    private void Rebuild()
    {
        StopAllStoryboards();
        rootCanvas.Children.Clear();
        parts.Clear();

        var def = KineticIconRegistry.Get(IconKind);
        foreach (var partDef in def.Parts)
        {
            var transform = new CompositeTransform { CenterX = partDef.PivotX, CenterY = partDef.PivotY };
            var partCanvas = new Canvas { Width = 24, Height = 24, RenderTransform = transform };

            Canvas? inactiveLayer = BuildLayer(partDef.InactiveLayers, inactiveStrokeBrush, inactiveStrokeBrush, accentFillBrush, 0.86);
            Canvas? activeFillLayer = BuildLayer(partDef.ActiveFillLayers, activeStrokeBrush, activeFillBrush, accentFillBrush, 0.0);
            Canvas? activeStrokeLayer = BuildLayer(partDef.ActiveStrokeLayers, activeStrokeBrush, activeFillBrush, accentFillBrush, 0.0);
            Canvas? accentOnlyLayer = BuildLayer(partDef.AccentOnlyLayers, activeStrokeBrush, activeFillBrush, accentFillBrush, 0.0);

            if (inactiveLayer is not null) partCanvas.Children.Add(inactiveLayer);
            if (activeFillLayer is not null) partCanvas.Children.Add(activeFillLayer);
            if (activeStrokeLayer is not null) partCanvas.Children.Add(activeStrokeLayer);
            if (accentOnlyLayer is not null) partCanvas.Children.Add(accentOnlyLayer);

            rootCanvas.Children.Add(partCanvas);
            parts.Add(new PartRuntime(partDef, partCanvas, transform, inactiveLayer, activeFillLayer, activeStrokeLayer, accentOnlyLayer));
        }

        hasBuilt = true;
        ApplyVisualSnap(currentActive);
    }

    private static Canvas? BuildLayer(
        IReadOnlyList<KineticVectorLayer> vectors,
        Brush strokeBrush,
        Brush fillBrush,
        Brush accentBrush,
        double initialOpacity)
    {
        if (vectors.Count == 0) return null;
        var layer = new Canvas { Width = 24, Height = 24, Opacity = initialOpacity };
        foreach (var v in vectors)
        {
            var stroke = v.HasStroke ? strokeBrush : null;
            var fill = v.HasFill ? (v.IsAccentFill ? accentBrush : fillBrush) : null;
            layer.Children.Add(CreateVectorPath(v.Data, stroke, fill, v.StrokeThickness));
        }
        return layer;
    }

    private static Path CreateVectorPath(string data, Brush? stroke, Brush? fill, double strokeThickness)
    {
        var path = (Path)XamlReader.Load(
            $"<Path xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Data=\"{data}\"/>");
        path.Stroke = stroke;
        path.Fill = fill;
        path.StrokeThickness = strokeThickness;
        path.StrokeStartLineCap = PenLineCap.Round;
        path.StrokeEndLineCap = PenLineCap.Round;
        path.StrokeLineJoin = PenLineJoin.Round;
        return path;
    }

    public void SetActive(bool active, bool animate, bool reducedMotion)
    {
        if (!hasBuilt) Rebuild();
        bool changed = currentActive != active;
        currentActive = active;
        if (IsActive != active)
        {
            updatingIsActiveProperty = true;
            try
            {
                SetValue(IsActiveProperty, active);
            }
            finally
            {
                updatingIsActiveProperty = false;
            }
        }

        bool shouldReduce = reducedMotion || MotionSpringHelper.ShouldReduceMotion(reducedMotion);
        if (!animate || shouldReduce || !changed)
        {
            StopActiveStoryboard();
            ApplyVisualSnap(active);
            return;
        }

        // Snapshot LIVE animated state BEFORE stopping storyboard so mid-flight retargeting never jumps!
        var snapshots = parts.Select(p => new LiveSnapshot(
            p.Transform.TranslateX, p.Transform.TranslateY,
            p.Transform.ScaleX, p.Transform.ScaleY,
            p.Transform.Rotation,
            p.Inactive?.Opacity ?? 0,
            p.ActiveFill?.Opacity ?? 0,
            p.ActiveStroke?.Opacity ?? 0,
            p.AccentOnly?.Opacity ?? 0)).ToArray();

        StopActiveStoryboard();

        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            var s = snapshots[i];
            p.Transform.TranslateX = s.X;
            p.Transform.TranslateY = s.Y;
            p.Transform.ScaleX = s.ScaleX;
            p.Transform.ScaleY = s.ScaleY;
            p.Transform.Rotation = s.Rotation;
            if (p.Inactive is not null) p.Inactive.Opacity = s.InactiveOp;
            if (p.ActiveFill is not null) p.ActiveFill.Opacity = s.ActiveFillOp;
            if (p.ActiveStroke is not null) p.ActiveStroke.Opacity = s.ActiveStrokeOp;
            if (p.AccentOnly is not null) p.AccentOnly.Opacity = s.AccentOp;
        }

        var sb = new Storyboard();
        var fadeEase = new CubicEase { EasingMode = EasingMode.EaseOut };

        for (int i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            var s = snapshots[i];
            var tr = part.Def.Transition;
            var targetPose = active ? part.Def.ActivePose : part.Def.InactivePose;
            var delay = TimeSpan.FromMilliseconds(active ? tr.DelayMs : 0);
            int durMs = active ? tr.OnDurationMs : tr.OffDurationMs;
            EasingFunctionBase motionEase = active && tr.UseBackEaseOn
                ? new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = tr.BackAmplitude }
                : new CubicEase { EasingMode = EasingMode.EaseOut };

            // Layer crossfade from LIVE opacity
            if (part.Inactive is not null)
                AddDouble(sb, part.Inactive, "Opacity", s.InactiveOp, active ? 0.0 : 0.86, active ? 200 : 240, TimeSpan.Zero, fadeEase);
            if (part.ActiveFill is not null)
                AddDouble(sb, part.ActiveFill, "Opacity", s.ActiveFillOp, active ? 1.0 : 0.0, active ? 220 : 210, delay, fadeEase);
            if (part.ActiveStroke is not null)
                AddDouble(sb, part.ActiveStroke, "Opacity", s.ActiveStrokeOp, active ? 1.0 : 0.0, active ? 210 : 220, delay, fadeEase);
            if (part.AccentOnly is not null)
                AddDouble(sb, part.AccentOnly, "Opacity", s.AccentOp, active ? 1.0 : 0.0, active ? 230 : 190, delay, fadeEase);

            // Continuous two-pose transform interpolation from LIVE values
            if (Math.Abs(s.X - targetPose.X) > 0.001)
                AddDouble(sb, part.Transform, "TranslateX", s.X, targetPose.X, durMs, delay, motionEase);
            if (Math.Abs(s.Y - targetPose.Y) > 0.001)
                AddDouble(sb, part.Transform, "TranslateY", s.Y, targetPose.Y, durMs, delay, motionEase);
            if (Math.Abs(s.ScaleX - targetPose.ScaleX) > 0.001)
                AddDouble(sb, part.Transform, "ScaleX", s.ScaleX, targetPose.ScaleX, durMs, delay, motionEase);
            if (Math.Abs(s.ScaleY - targetPose.ScaleY) > 0.001)
                AddDouble(sb, part.Transform, "ScaleY", s.ScaleY, targetPose.ScaleY, durMs, delay, motionEase);

            if (tr.ForwardCoastOnOff)
            {
                double step = tr.CoastStepDeg > 0 ? tr.CoastStepDeg : 180.0;
                double onSpin = tr.OnSpinDeg > 0 ? tr.OnSpinDeg : step;
                double liveRot = s.Rotation;
                double targetRot;
                if (active)
                {
                    double mod = ((liveRot % step) + step) % step;
                    if (mod < 0.01) { liveRot = 0; part.Transform.Rotation = 0; }
                    targetRot = liveRot + onSpin;
                    AddDouble(sb, part.Transform, "Rotation", liveRot, targetRot, durMs, delay, motionEase);
                }
                else
                {
                    // Always decelerate smoothly FORWARD to the next symmetric resting angle!
                    targetRot = Math.Ceiling((liveRot + Math.Max(step, 120.0)) / step) * step;
                    AddDouble(sb, part.Transform, "Rotation", liveRot, targetRot, durMs, TimeSpan.Zero, new CubicEase { EasingMode = EasingMode.EaseOut });
                }
            }
            else if (Math.Abs(s.Rotation - targetPose.Rotation) > 0.01)
            {
                AddDouble(sb, part.Transform, "Rotation", s.Rotation, targetPose.Rotation, durMs, delay, motionEase);
            }
        }

        activeStoryboard = sb;
        sb.Completed += (_, _) =>
        {
            if (ReferenceEquals(activeStoryboard, sb))
            {
                activeStoryboard = null;
                ApplyVisualSnap(currentActive);
            }
        };
        sb.Begin();
    }

    public void TriggerPulse(bool reducedMotion)
    {
        if (reducedMotion || MotionSpringHelper.ShouldReduceMotion(reducedMotion)) return;
        pulseStoryboard?.Stop();
        pulseStoryboard = null;

        var sb = new Storyboard();
        var tMid = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220));
        var tEnd = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(500));

        foreach (var part in parts)
        {
            var off = part.Def.InactivePose;
            var on = part.Def.ActivePose;
            if (part.Inactive is not null)
                AddKeyFramePulse(sb, part.Inactive, "Opacity", part.Inactive.Opacity, 0.0, 0.86, tMid, tEnd);
            if (part.ActiveFill is not null)
                AddKeyFramePulse(sb, part.ActiveFill, "Opacity", part.ActiveFill.Opacity, 1.0, 0.0, tMid, tEnd);
            if (part.ActiveStroke is not null)
                AddKeyFramePulse(sb, part.ActiveStroke, "Opacity", part.ActiveStroke.Opacity, 1.0, 0.0, tMid, tEnd);
            if (part.AccentOnly is not null)
                AddKeyFramePulse(sb, part.AccentOnly, "Opacity", part.AccentOnly.Opacity, 1.0, 0.0, tMid, tEnd);
            AddKeyFramePulse(sb, part.Transform, "TranslateX", part.Transform.TranslateX, on.X, off.X, tMid, tEnd);
            AddKeyFramePulse(sb, part.Transform, "TranslateY", part.Transform.TranslateY, on.Y, off.Y, tMid, tEnd);
            AddKeyFramePulse(sb, part.Transform, "ScaleX", part.Transform.ScaleX, on.ScaleX, off.ScaleX, tMid, tEnd);
            AddKeyFramePulse(sb, part.Transform, "ScaleY", part.Transform.ScaleY, on.ScaleY, off.ScaleY, tMid, tEnd);
            AddKeyFramePulse(sb, part.Transform, "Rotation", part.Transform.Rotation, on.Rotation, off.Rotation, tMid, tEnd);
        }

        pulseStoryboard = sb;
        sb.Completed += (_, _) =>
        {
            if (ReferenceEquals(pulseStoryboard, sb))
            {
                pulseStoryboard = null;
                ApplyVisualSnap(currentActive);
            }
        };
        sb.Begin();
    }

    private void ApplyVisualSnap(bool active)
    {
        foreach (var p in parts)
        {
            if (p.Inactive is not null) p.Inactive.Opacity = active ? 0.0 : 0.86;
            if (p.ActiveFill is not null) p.ActiveFill.Opacity = active ? 1.0 : 0.0;
            if (p.ActiveStroke is not null) p.ActiveStroke.Opacity = active ? 1.0 : 0.0;
            if (p.AccentOnly is not null) p.AccentOnly.Opacity = active ? 1.0 : 0.0;

            var pose = active ? p.Def.ActivePose : p.Def.InactivePose;
            p.Transform.TranslateX = pose.X;
            p.Transform.TranslateY = pose.Y;
            p.Transform.ScaleX = pose.ScaleX;
            p.Transform.ScaleY = pose.ScaleY;
            // Forward-coast rotors always normalize cleanly to 0° when settled at rest!
            p.Transform.Rotation = p.Def.Transition.ForwardCoastOnOff ? 0.0 : pose.Rotation;
        }
    }

    private void StopActiveStoryboard()
    {
        if (activeStoryboard is null) return;
        activeStoryboard.Stop();
        activeStoryboard = null;
    }

    private void StopAllStoryboards()
    {
        StopActiveStoryboard();
        if (pulseStoryboard is not null)
        {
            pulseStoryboard.Stop();
            pulseStoryboard = null;
        }
    }

    private static void AddDouble(
        Storyboard sb,
        DependencyObject target,
        string property,
        double from,
        double to,
        int durationMs,
        TimeSpan beginTime,
        EasingFunctionBase easing)
    {
        var anim = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = new Duration(TimeSpan.FromMilliseconds(durationMs)),
            BeginTime = beginTime,
            EasingFunction = easing
        };
        Storyboard.SetTarget(anim, target);
        Storyboard.SetTargetProperty(anim, property);
        sb.Children.Add(anim);
    }

    private static void AddKeyFramePulse(
        Storyboard sb,
        DependencyObject target,
        string property,
        double from,
        double mid,
        double end,
        KeyTime tMid,
        KeyTime tEnd)
    {
        if (Math.Abs(from - mid) < 0.001 && Math.Abs(mid - end) < 0.001) return;
        var anim = new DoubleAnimationUsingKeyFrames();
        anim.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = tMid, Value = mid, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        anim.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = tEnd, Value = end, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });
        Storyboard.SetTarget(anim, target);
        Storyboard.SetTargetProperty(anim, property);
        sb.Children.Add(anim);
    }

    private readonly record struct LiveSnapshot(
        double X, double Y, double ScaleX, double ScaleY, double Rotation,
        double InactiveOp, double ActiveFillOp, double ActiveStrokeOp, double AccentOp);

    private sealed record PartRuntime(
        KineticPartDef Def,
        Canvas Host,
        CompositeTransform Transform,
        Canvas? Inactive,
        Canvas? ActiveFill,
        Canvas? ActiveStroke,
        Canvas? AccentOnly);
}
