using System.ComponentModel;
using System.Linq;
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
    }
}
