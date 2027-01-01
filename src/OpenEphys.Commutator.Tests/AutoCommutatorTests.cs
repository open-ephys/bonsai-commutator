using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Xml;
using Bonsai;
using Bonsai.Expressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace OpenEphys.Commutator.Tests
{
    [TestClass]
    public class AutoCommutatorTests
    {
        static WorkflowBuilder LoadWorkflow()
        {
            var assembly = typeof(SerialCommutator).Assembly;
            using var stream = assembly.GetManifestResourceStream("OpenEphys.Commutator.AutoCommutator.bonsai");
            Assert.IsNotNull(stream, "The workflow is not embedded in the library.");
            using var reader = XmlReader.Create(stream);
            return (WorkflowBuilder)WorkflowBuilder.Serializer.Deserialize(reader);
        }

        [TestMethod]
        public void Workflow_ContainsOperators()
        {
            var elements = LoadWorkflow().Workflow
                .Select(node => ExpressionBuilder.GetWorkflowElement(node.Value))
                .ToList();
            Assert.AreEqual(1, elements.OfType<QuaternionToTwist>().Count());
            Assert.AreEqual(1, elements.OfType<SerialCommutator>().Count());
            Assert.IsFalse(elements.OfType<UnknownTypeBuilder>().Any());
        }

        [TestMethod]
        [DataRow("PortName")]
        [DataRow("Enable")]
        [DataRow("EnableLed")]
        public void Workflow_ExternalizesProperty(string name)
        {
            var properties = TypeDescriptor.GetProperties(LoadWorkflow().Workflow);
            Assert.IsNotNull(properties[name]);
        }

        [TestMethod]
        public void Workflow_FollowsTotalTwist()
        {
            var elements = LoadWorkflow().Workflow
                .Select(node => ExpressionBuilder.GetWorkflowElement(node.Value))
                .ToList();
            Assert.AreEqual(TwistOutput.Total, elements.OfType<QuaternionToTwist>().Single().Output);
            Assert.AreEqual(MotionMode.Absolute, elements.OfType<SerialCommutator>().Single().MotionMode);
        }

        [TestMethod]
        public void RotationAxis_LoadsAsHeadstageAxis()
        {
            const string Xml = @"<?xml version=""1.0"" encoding=""utf-8""?>
<WorkflowBuilder Version=""2.8.5""
                 xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
                 xmlns:commutator=""clr-namespace:OpenEphys.Commutator;assembly=OpenEphys.Commutator""
                 xmlns=""https://bonsai-rx.org/2018/workflow"">
  <Workflow>
    <Nodes>
      <Expression xsi:type=""Combinator"">
        <Combinator xsi:type=""commutator:QuaternionToTwist"">
          <commutator:RotationAxis>
            <commutator:X>1</commutator:X>
            <commutator:Y>0</commutator:Y>
            <commutator:Z>0</commutator:Z>
          </commutator:RotationAxis>
        </Combinator>
      </Expression>
    </Nodes>
    <Edges />
  </Workflow>
</WorkflowBuilder>";
            using var reader = XmlReader.Create(new StringReader(Xml));
            var workflow = (WorkflowBuilder)WorkflowBuilder.Serializer.Deserialize(reader);
            var twist = (QuaternionToTwist)ExpressionBuilder.GetWorkflowElement(workflow.Workflow.Single().Value);
            Assert.AreEqual(Vector3.UnitX, twist.HeadstageAxis);

            using var writer = new StringWriter();
            WorkflowBuilder.Serializer.Serialize(writer, workflow);
            StringAssert.Contains(writer.ToString(), "HeadstageAxis");
            Assert.IsFalse(writer.ToString().Contains("RotationAxis"));
        }
    }
}
