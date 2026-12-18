using System;
using Wartroopers;

int assertions = 0;
for (int mask = 0; mask < 128; mask++)
{
    bool B(int bit) => (mask & (1 << bit)) != 0;
    bool actual = PilotRules.CanBoard(B(0), B(1), B(2), B(3), B(4), B(5), B(6));
    if (actual != (mask == 94)) throw new Exception("Board eligibility regression at " + mask);
    assertions++;
}
for (int mask = 0; mask < 16; mask++)
{
    bool B(int bit) => (mask & (1 << bit)) != 0;
    if (PilotRules.CanOperate(B(0), B(1), B(2), B(3)) != (mask == 15)) throw new Exception("Operation eligibility regression");
    assertions++;
}
WartrooperVisualSource[] source = { WartrooperVisualSource.North, WartrooperVisualSource.Sides,
    WartrooperVisualSource.South, WartrooperVisualSource.Sides };
for (int facing = 0; facing < 4; facing++)
{
    if (WartrooperVisualDirection.SourceFor(facing) != source[facing] ||
        WartrooperVisualDirection.MirrorFor(facing) != (facing == 3))
        throw new Exception("Wartrooper direction regression at " + facing);
    assertions++;
}
Console.WriteLine($"PASS: {assertions} eligibility and Wartrooper direction cases");
for (int mask = 0; mask < 8; mask++)
{
    bool canOperate = (mask & 1) != 0, service = (mask & 2) != 0, stun = (mask & 4) != 0;
    if (PilotRules.CanExecuteActions(canOperate, service, stun) != (mask == 1))
        throw new Exception("Action authorization leaked through lifecycle/service/stun state: " + mask);
}
if (!WartrooperAuthoringPolicy.AllowsFamily("A", null, false) ||
    WartrooperAuthoringPolicy.AllowsFamily("A", null, true) ||
    !WartrooperAuthoringPolicy.AllowsFamily("A", new[] { "A", "B" }, true) ||
    !WartrooperAuthoringPolicy.AllowsFamily("B", new[] { "A", "B" }, true) ||
    WartrooperAuthoringPolicy.AllowsFamily("C", new[] { "A", "B" }, false) ||
    WartrooperAuthoringPolicy.AllowsFamily(null, new[] { "A" }, true))
    throw new Exception("Visual family authoring contract violated");
Console.WriteLine("PASS: action state combinations and explicit shared/restricted visual family cases");
