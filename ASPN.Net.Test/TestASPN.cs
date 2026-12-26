using ASPN.Net.SingleToken;
using MathNet.Numerics.Distributions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ASPN.Net.Test;

[TestClass]
public class TestASPN
{
    [TestMethod]
    public void CreateASPN()
    {
        ASPNCreator creator = new();
        var start = creator.AddPlace("Start");
        var branch1 = creator.AddPlace("Branch1");
        var branch2 = creator.AddPlace("Branch2");

        var b1 = creator.AddTransition(new ImmediateTransition("b1",0.5));
        var b2 = creator.AddTransition(new ImmediateTransition("b2", 0.5));

       
        

        creator.AddOutgoingEdge(start, b1);
        creator.AddOutgoingEdge(start, b2);

        creator.SetIncomingEdge(b1,branch1);
        creator.SetIncomingEdge(b2, branch2);

        var t1 = creator.AddTransition(TimedTransitionMathNet.Create("tNormal","Normal",20,5)!);
        var t2 = creator.AddTransition(TimedTransitionMathNet.Create("tWeibull", "Weibull", 28, 7)!);

        creator.AddOutgoingEdge(branch1, t1);
        creator.AddOutgoingEdge(branch2, t2);

        creator.SetIncomingEdge(t1, start);
        creator.SetIncomingEdge(t2, start);

        var auidannjet = creator.AddOutputSymbol("auidannjet");
        var kartoffelvollerntemaschine = creator.AddOutputSymbol("kartoffelvollerntemaschine");
        var super = creator.AddOutputSymbol("Supercalifragilisticexpialigetisch");
        
        creator.AddOutput(auidannjet, start, 0.6);
        creator.AddOutput(kartoffelvollerntemaschine, t1, 0.7);
        creator.AddOutput(super, t2, 0.2);

        var aspn = creator.Build();
        Assert.AreEqual(4, aspn.CountSymbols);
        Assert.AreEqual(4, aspn.CountTransitions);
        Assert.AreEqual(3, aspn.CountPlaces);
        Assert.AreEqual(0.7, aspn[t1, kartoffelvollerntemaschine], 0.00001);
        Assert.AreEqual(0, aspn[t1, super], 0.00001);

    }

    public ASPN.Net.SingleToken.ASPN Create()
    {
        ASPNCreator creator = new();
        var start = creator.AddPlace("Start");
        var branch1 = creator.AddPlace("Branch1");
        var branch2 = creator.AddPlace("Branch2");

        var b1 = creator.AddTransition(new ImmediateTransition("b1", 0.5));
        var b2 = creator.AddTransition(new ImmediateTransition("b2", 0.5));




        creator.AddOutgoingEdge(start, b1);
        creator.AddOutgoingEdge(start, b2);

        creator.SetIncomingEdge(b1, branch1);
        creator.SetIncomingEdge(b2, branch2);

        var t1 = creator.AddTransition(TimedTransitionMathNet.Create("tNormal", "Normal", 20, 5)!);
        var t2 = creator.AddTransition(TimedTransitionMathNet.Create("tWeibull", "Weibull", 7, 28)!);

        creator.AddOutgoingEdge(branch1, t1);
        creator.AddOutgoingEdge(branch2, t2);

        creator.SetIncomingEdge(t1, start);
        creator.SetIncomingEdge(t2, start);

        var auidannjet = creator.AddOutputSymbol("auidannjet");
        var kartoffelvollerntemaschine = creator.AddOutputSymbol("kartoffelvollerntemaschine");
        var super = creator.AddOutputSymbol("Supercalifragilisticexpialigetisch");

        creator.AddOutput(auidannjet, branch2, 0.01);
        creator.AddOutput(kartoffelvollerntemaschine, t1, 0.7);
        creator.AddOutput(super, t2, 0.2);

        return creator.Build();
    }

    [TestMethod]
    public void Simulate()
    {
        var aspn = Create();
        var erg = aspn.Simulate(new PlaceId(0), 1000000, 1);
    }
}
