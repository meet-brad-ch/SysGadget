using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using SysGadget.Core;
using Xunit;

namespace SysGadget.App.Tests
{
    public class ViewModelTests
    {
        [Fact]
        public void GroupViewModel_Update_SplitsCompactRows_AndSetsHasFlags()
        {
            GroupViewModel group = new GroupViewModel(MeterCatalog.CpuGroup, "CPU", Colors.Red);

            group.Update(new GroupSection(MeterCatalog.CpuGroup, "CPU", new[]
            {
                new MeterRow("Total", "20 %", 20.0, true),
                new MeterRow("Core 0", "95 %", 95.0, true, true),
            }));

            Assert.Equal("Total", group.Rows.Single().Label);
            Assert.Single(group.CompactRows);
            Assert.Equal("Core 0: 95 %", group.CompactRows[0].ToolTip);
            Assert.Equal(2, group.CompactRows[0].Level);
            Assert.True(group.HasRows);
            Assert.True(group.HasStrip);
            Assert.True(group.HasBody);

            group.Update(new GroupSection(MeterCatalog.CpuGroup, "CPU", new[] { new MeterRow("Total", "20 %", 20.0, true) }));

            Assert.True(group.HasRows);
            Assert.False(group.HasStrip);

            group.Update(new GroupSection(MeterCatalog.CpuGroup, "CPU", Array.Empty<MeterRow>()));

            Assert.False(group.HasBody);
        }

        [Fact]
        public void GroupViewModel_Update_PutsTheDeviceNameAboveTheFirstRowOfEachDeviceOnly()
        {
            GroupViewModel group = new GroupViewModel(MeterCatalog.GpuGroup, "GPU", Colors.Red);

            group.Update(new GroupSection(MeterCatalog.GpuGroup, "GPU", new[]
            {
                new MeterRow("Load", "30 %", 30.0, true, device: "RTX 4090"),
                new MeterRow("Temp", "50 °C", 0.0, false, device: "RTX 4090"),
                new MeterRow("Load", "5 %", 5.0, true, device: "UHD Graphics 770"),
            }));

            Assert.Equal(new[] { "RTX 4090", "", "UHD Graphics 770" }, group.Rows.Select(r => r.Heading));
            Assert.Equal(new[] { true, false, true }, group.Rows.Select(r => r.HasHeading));

            group.Update(new GroupSection(MeterCatalog.CpuGroup, "CPU", new[] { new MeterRow("Total", "20 %", 20.0, true) }));

            Assert.False(group.Rows.Single().HasHeading);
        }

        [Fact]
        public void GroupViewModel_Brushes_TintTheCardTowardsItsAccent()
        {
            Color accent = Color.FromRgb(0x4D, 0xA3, 0xFF);
            GroupViewModel cpu = new GroupViewModel(MeterCatalog.CpuGroup, "CPU", accent);

            Color card = ((SolidColorBrush)cpu.CardBrush).Color;
            Color border = ((SolidColorBrush)cpu.CardBorderBrush).Color;

            Assert.Equal(accent, ((SolidColorBrush)cpu.AccentBrush).Color);
            Assert.InRange(card.B, 0x27, border.B); // neutral card < tinted card < border < accent
            Assert.InRange(border.B, card.B, accent.B);
            Assert.True(cpu.CardBrush.IsFrozen);
        }

        [Fact]
        public void LabelMaxWidth_GrowsWithTheCard_ButNeverBelowItsMinimum()
        {
            GadgetViewModel view = new GadgetViewModel { SectionWidth = 224 };
            List<string> raised = new List<string>();
            view.PropertyChanged += (sender, args) => raised.Add(args.PropertyName!);

            double narrow = view.LabelMaxWidth;
            view.SectionWidth = 400;

            Assert.Equal(84.0, narrow, 6);
            Assert.Equal(260.0, view.LabelMaxWidth, 6);
            Assert.Contains(nameof(GadgetViewModel.LabelMaxWidth), raised);
            view.SectionWidth = 150;
            Assert.Equal(64.0, view.LabelMaxWidth, 6);
        }

        [Fact]
        public void TextLabelMaxWidth_GivesRowsWithoutABarMoreRoom()
        {
            GadgetViewModel view = new GadgetViewModel { SectionWidth = 224 };

            Assert.Equal(162.0, view.TextLabelMaxWidth, 6);
            Assert.True(view.TextLabelMaxWidth > view.LabelMaxWidth);
        }

        [Fact]
        public void RowViewModel_Level_TakesTheBuildersAlert_OverTheBarFill()
        {
            RowViewModel row = new RowViewModel();

            row.Update(new MeterRow("990 PRO Composite", "72 °C", 0.0, false, false, string.Empty, AlertLevel.Warning), string.Empty);
            Assert.Equal(1, row.Level);

            row.Update(new MeterRow("Total", "95 %", 95.0, true), string.Empty);
            Assert.Equal(2, row.Level);

            row.Update(new MeterRow("Time", "Sun 10:00:00", 0.0, false), string.Empty);
            Assert.Equal(0, row.Level);
        }

        [Fact]
        public void RainbowPalette_RunsFromRedToViolet_EvenlyOverTheCards()
        {
            Color first = RainbowPalette.Accent(0, 7);
            Color middle = RainbowPalette.Accent(3, 7);
            Color last = RainbowPalette.Accent(6, 7);

            Assert.True(first.R > first.G && first.R > first.B, "first card red: " + first);
            Assert.True(middle.G > middle.R && middle.G > middle.B, "middle card green: " + middle);
            Assert.True(last.B > last.G && last.R > last.G, "last card violet: " + last);
            Assert.Equal(first, RainbowPalette.Accent(0, 1));
            Assert.Equal(7, Enumerable.Range(0, 7).Select(i => RainbowPalette.Accent(i, 7)).Distinct().Count());
            Assert.Throws<System.ArgumentOutOfRangeException>(() => RainbowPalette.Accent(3, 3));
        }

        [Fact]
        public void GadgetViewModel_Update_ColoursTheCardsByPosition()
        {
            GadgetViewModel view = new GadgetViewModel();
            GroupSection cpu = new GroupSection(MeterCatalog.CpuGroup, "CPU", Array.Empty<MeterRow>());
            GroupSection memory = new GroupSection(MeterCatalog.MemoryGroup, "Memory", Array.Empty<MeterRow>());
            GroupSection gpu = new GroupSection(MeterCatalog.GpuGroup, "GPU", Array.Empty<MeterRow>());

            view.Update(new[] { cpu, memory, gpu });
            Color gpuWhenLast = ((SolidColorBrush)view.Groups[2].AccentBrush).Color;
            view.Update(new[] { gpu, cpu });

            Assert.Equal(RainbowPalette.Accent(2, 3), gpuWhenLast);
            Assert.Equal(RainbowPalette.Accent(0, 2), ((SolidColorBrush)view.Groups[0].AccentBrush).Color);
            Assert.Equal(RainbowPalette.Accent(1, 2), ((SolidColorBrush)view.Groups[1].AccentBrush).Color);
        }

        [Fact]
        public void GadgetViewModel_Update_KeepsCardsWhenGroupsStayTheSame_AndRebuildsOnChange()
        {
            GadgetViewModel view = new GadgetViewModel();
            GroupSection cpu = new GroupSection(MeterCatalog.CpuGroup, "CPU", Array.Empty<MeterRow>());
            GroupSection gpu = new GroupSection(MeterCatalog.GpuGroup, "GPU", Array.Empty<MeterRow>());

            view.Update(new[] { cpu, gpu });
            GroupViewModel first = view.Groups[0];
            view.Update(new[] { cpu, gpu });

            Assert.Same(first, view.Groups[0]);

            view.Update(new[] { gpu });

            Assert.Equal(MeterCatalog.GpuGroup, view.Groups.Single().Id);
        }

        [Fact]
        public void SettingsTreeNode_ShowInThinBar_MovesTheMarkToAnyItem_AndTicksIt()
        {
            GadgetSettings working = GadgetSettings.CreateDefault();
            List<SettingsTreeNode> tree = SettingsTreeNode.Build(working, new HashSet<string>(), null);
            SettingsTreeNode memory = tree.Single(n => n.Id == MeterCatalog.MemoryGroup);
            SettingsTreeNode ram = memory.Children.Single(c => c.Id == MeterCatalog.Ram);
            SettingsTreeNode commit = memory.Children.Single(c => c.Id == MeterCatalog.Commit);
            List<string> raised = new List<string>();
            ram.PropertyChanged += (sender, args) => raised.Add(args.PropertyName!);

            commit.ShowInThinBar();

            Assert.True(commit.IsChecked);
            Assert.True(commit.IsThinItem);
            Assert.False(ram.IsThinItem);
            Assert.Contains(nameof(SettingsTreeNode.IsThinItem), raised);
            Assert.Equal(MeterCatalog.Commit, working.ThinEntry(MeterCatalog.MemoryGroup)!.Key);
        }

        [Fact]
        public void SettingsTreeNode_IsThinItem_MarksTheFirstTickedItem_AndFollowsTheTicks()
        {
            GadgetSettings working = GadgetSettings.CreateDefault();
            List<SettingsTreeNode> tree = SettingsTreeNode.Build(working, new HashSet<string>(), null);
            SettingsTreeNode cpu = tree.Single(n => n.Id == MeterCatalog.CpuGroup);
            SettingsTreeNode total = cpu.Children.Single(c => c.Id == MeterCatalog.CpuTotal);
            SettingsTreeNode cores = cpu.Children.Single(c => c.Id == MeterCatalog.CpuCores);
            List<string> raised = new List<string>();
            cores.PropertyChanged += (sender, args) => raised.Add(args.PropertyName!);

            Assert.True(total.IsThinItem);
            Assert.False(cores.IsThinItem);
            Assert.False(cpu.IsThinItem);

            total.IsChecked = false;

            Assert.True(cores.IsThinItem);
            Assert.Contains(nameof(SettingsTreeNode.IsThinItem), raised);
        }

        [Fact]
        public void SettingsTreeNode_Accepts_GroupsAmongGroups_AndItemsInsideTheirOwnGroup()
        {
            List<SettingsTreeNode> tree = SettingsTreeNode.Build(GadgetSettings.CreateDefault(), new HashSet<string>(), null);
            SettingsTreeNode cpu = tree.Single(n => n.Id == MeterCatalog.CpuGroup);
            SettingsTreeNode memory = tree.Single(n => n.Id == MeterCatalog.MemoryGroup);
            SettingsTreeNode total = cpu.Children[0];
            SettingsTreeNode cores = cpu.Children[1];
            SettingsTreeNode ram = memory.Children[0];

            Assert.True(memory.Accepts(cpu));
            Assert.True(total.Accepts(cores));
            Assert.False(total.Accepts(total));
            Assert.False(ram.Accepts(cores));
            Assert.False(cpu.Accepts(total));
            Assert.False(total.Accepts(cpu));
        }

        [Fact]
        public void SettingsTreeNode_EachDisk_HasReadWriteFreeEntries_ThatCanBeTickedAndAccepted()
        {
            GadgetSettings working = GadgetSettings.CreateDefault();
            working.AddInstances(new[]
            {
                new InstanceRef(MeterCatalog.DiskRead, "1 C:"),
                new InstanceRef(MeterCatalog.DiskWrite, "1 C:"),
                new InstanceRef(MeterCatalog.DiskFree, "1 C:"),
            });

            List<SettingsTreeNode> tree = SettingsTreeNode.Build(working, new HashSet<string>(), null);
            SettingsTreeNode storage = tree.Single(n => n.Id == MeterCatalog.StorageGroup);

            Assert.Equal(new[] { "1 C: Read", "1 C: Write", "1 C: Free" }, storage.Children.Select(c => c.Title));
            Assert.True(storage.Children[0].Accepts(storage.Children[2]));
            Assert.True(storage.Children[0].IsThinItem);

            storage.Children[0].IsChecked = false;

            Assert.False(working.IsItemVisible("storage.read|1 C:"));
            Assert.True(storage.Children[1].IsThinItem);
        }

        [Fact]
        public void SettingsTreeNode_Checkboxes_WriteIntoTheSettings_InDisplayOrder()
        {
            GadgetSettings working = GadgetSettings.CreateDefault();
            working.PlaceGroup(MeterCatalog.GpuGroup, MeterCatalog.CpuGroup, false);

            List<SettingsTreeNode> tree = SettingsTreeNode.Build(working, new HashSet<string> { MeterCatalog.CpuGroup }, MeterCatalog.Ram);

            Assert.Equal(MeterCatalog.GpuGroup, tree[0].Id);
            Assert.Equal("GPU", tree[0].Title);
            Assert.False(tree.Single(n => n.Id == MeterCatalog.CpuGroup).IsExpanded);
            SettingsTreeNode memory = tree.Single(n => n.Id == MeterCatalog.MemoryGroup);
            Assert.True(memory.Children.Single(c => c.Id == MeterCatalog.Ram).IsSelected);

            memory.IsChecked = false;
            memory.Children.Single(c => c.Id == MeterCatalog.Commit).IsChecked = true;

            Assert.False(working.IsGroupVisible(MeterCatalog.MemoryGroup));
            Assert.True(working.IsItemVisible(MeterCatalog.Commit));
            Assert.Equal(new[] { MeterCatalog.CpuGroup }, SettingsTreeNode.ClosedGroups(tree));
        }
    }
}
