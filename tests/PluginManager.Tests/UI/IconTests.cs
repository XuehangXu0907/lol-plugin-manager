using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using PluginManager.App;
using PluginManager.UI;
using Xunit;

namespace PluginManager.Tests.UI
{
    public class IconTests
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern uint ExtractIconEx(string file, int index, IntPtr[] large, IntPtr[] small, uint count);

        [Fact]
        public void ExeCarriesAnIcon()
        {
            // Index -1 with no arrays returns how many icons the file holds.
            Assert.True(ExtractIconEx(typeof(Controller).Assembly.Location, -1, null, null, 0) >= 1);
        }

        // ICONDIR: reserved, type 1, count; then 16-byte entries: width, height (0 means 256), colours, reserved,
        // planes, bit count, size, offset.
        private static List<(int Size, int Bits)> Entries(Stream stream)
        {
            var reader = new BinaryReader(stream);
            Assert.Equal(0, reader.ReadUInt16());
            Assert.Equal(1, reader.ReadUInt16());
            int count = reader.ReadUInt16();
            var list = new List<(int, int)>();
            for (int i = 0; i < count; i++)
            {
                int width = reader.ReadByte();
                reader.ReadByte(); reader.ReadByte(); reader.ReadByte();
                reader.ReadUInt16();
                int bits = reader.ReadUInt16();
                reader.ReadUInt32(); reader.ReadUInt32();
                list.Add((width == 0 ? 256 : width, bits));
            }
            return list;
        }

        [Fact]
        public void EmbeddedIconHasEverySize()
        {
            using (Stream stream = typeof(Controller).Assembly.GetManifestResourceStream("PluginManager.leagueforge.ico"))
            {
                Assert.NotNull(stream);
                var entries = Entries(stream);
                Assert.Equal(new[] { 16, 20, 24, 32, 40, 48, 64, 256 }, entries.Select(e => e.Size).OrderBy(s => s).ToArray());
                Assert.All(entries, e => Assert.Equal(32, e.Bits));
            }
        }

        [Fact]
        public void WindowUsesTheAppIcon()
        {
            using (var form = new MainForm(null, new Options()))
                Assert.Same(AppIcon.Shared, form.Icon);
        }
    }
}
