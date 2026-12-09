using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using PluginManager.Core;
using Xunit;

namespace PluginManager.Tests.Core
{
    public class JsonTests
    {
        [DataContract]
        private class Sample
        {
            [DataMember(Name = "name")] public Dictionary<string, string> Name;
        }

        [Fact]
        public void DictionaryIsAPlainObject() =>
            Assert.Equal("{\"name\":{\"en\":\"A\",\"zh\":\"甲\"}}",
                Json.Write(new Sample { Name = new Dictionary<string, string> { ["en"] = "A", ["zh"] = "甲" } }));

        [Fact]
        public void RoundTrips() => Assert.Equal("甲", Json.Parse<Sample>("{\"name\":{\"zh\":\"甲\"}}").Name["zh"]);

        [Fact]
        public void BadJsonThrowsFormatException() => Assert.Throws<FormatException>(() => Json.Parse<Sample>("{nope"));
    }
}
