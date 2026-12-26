using MathNet.Numerics.Distributions;

namespace ASPN.Net.Test
{
    [TestClass]
    public class ASPNCreatorAddXTest
    {
        [TestMethod]
        public void TestMethod()
        {
            ASPN.Net.SingleToken.ASPNCreator creator = new();
            var arrOrd = creator.AddTransition(new ASPN.Net.SingleToken.TimedTransitionMathNet<Normal>("ArrivalOrd", new Normal(22.5, 5)));
            var arrVip = creator.AddTransition(new ASPN.Net.SingleToken.TimedTransitionMathNet<Normal>("ArrivalVIP", new Normal(45, 5)));
            var servVIP = creator.AddTransition(new ASPN.Net.SingleToken.TimedTransitionMathNet<Weibull>("ServiceVIP", new Weibull(16, 2)));
            var servOrd = creator.AddTransition(new ASPN.Net.SingleToken.TimedTransitionMathNet<Weibull>("ServiceOrd", new Weibull(12, 2)));
            
            creator.AddPlace("QueueOrd");
            creator.AddPlace("QueueVIP");
            creator.AddPlace("ServiceOrd");
            creator.AddPlace("ServiceVIP");
            creator.AddPlace("EmployeeIdle");

            var door = creator.AddOutputSymbol("Door");
            /*
            try
            {
                var tmp = creator.AddTransition(new ASPN.Net.SingleToken.TimedTransitionMathNet<Weibull>("ServiceOrd", new Weibull(12, 2)));
                Assert.AreEqual(servOrd, tmp);
            }
            catch { Assert.Fail(); }*/
            try
            {
                var tmp = creator.AddTransition(new ASPN.Net.SingleToken.TimedTransitionMathNet<Normal>("ServiceOrd", new Normal(12, 2)));
                Assert.Fail();
            }
            catch { }
            try
            {
                var tmp = creator.AddTransition(new ASPN.Net.SingleToken.TimedTransitionMathNet<Weibull>("ServiceOrd", new Weibull(16, 2)));
                Assert.Fail();
            }
            catch { }

            

            creator.AddOutput(door, arrOrd, 1.0);
            creator.AddOutput(door, servOrd, 1.0);
            creator.AddOutput(door, servVIP, 1.0);
            creator.AddOutput(door, arrVip, 1.0);
        }
    }
}