using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Media;
using SysGadget.Core;

namespace SysGadget.App
{
    /// <summary>The view of one <see cref="GroupSection"/>: a card with a title header, rows and an optional core strip.</summary>
    internal sealed class GroupViewModel : ObservableObject
    {
        private const double CardTint = 0.14;
        private const double BorderTint = 0.45;
        private static readonly Color CardBase = Color.FromRgb(0x1C, 0x1F, 0x27);

        /// <summary>Creates the view of a group.</summary>
        /// <param name="id">Group id.</param>
        /// <param name="title">Heading.</param>
        /// <param name="accent">The card colour; the gadget hands these out as a rainbow by position.</param>
        public GroupViewModel(string id, string title, Color accent)
        {
            Id = id;
            Title = title;
            AccentBrush = Frozen(accent);
            CardBrush = Frozen(Mix(CardBase, accent, CardTint));
            CardBorderBrush = Frozen(Mix(CardBase, accent, BorderTint));
        }

        /// <summary>The card colour: title text.</summary>
        public Brush AccentBrush { get; }

        /// <summary>Card background: the neutral card colour tinted towards the card colour.</summary>
        public Brush CardBrush { get; }

        /// <summary>Card border: a stronger tint of the card colour.</summary>
        public Brush CardBorderBrush { get; }

        /// <summary>Group id.</summary>
        public string Id { get; }

        /// <summary>Heading.</summary>
        public string Title { get; }

        /// <summary>The line rows, updated in place so the display does not flicker.</summary>
        public ObservableCollection<RowViewModel> Rows { get; } = new ObservableCollection<RowViewModel>();

        /// <summary>The compact strip cells (cores in strip mode).</summary>
        public ObservableCollection<RowViewModel> CompactRows { get; } = new ObservableCollection<RowViewModel>();

        /// <summary>Whether there are line rows.</summary>
        public bool HasRows => Rows.Count > 0;

        /// <summary>Whether there are strip cells.</summary>
        public bool HasStrip => CompactRows.Count > 0;

        /// <summary>Whether anything is shown below the title.</summary>
        public bool HasBody => HasRows || HasStrip;

        /// <summary>Shows a new sample of the group.</summary>
        /// <param name="section">The sampled group.</param>
        public void Update(GroupSection section)
        {
            Sync(Rows, section.Rows.Where(r => !r.Compact).ToList());
            Sync(CompactRows, section.Rows.Where(r => r.Compact).ToList());
            Raise(nameof(HasRows));
            Raise(nameof(HasStrip));
            Raise(nameof(HasBody));
        }

        private static void Sync(ObservableCollection<RowViewModel> target, List<MeterRow> rows)
        {
            while (target.Count > rows.Count)
            {
                target.RemoveAt(target.Count - 1);
            }

            while (target.Count < rows.Count)
            {
                target.Add(new RowViewModel());
            }

            string previousDevice = string.Empty;
            for (int i = 0; i < rows.Count; i++)
            {
                string device = rows[i].Device;
                target[i].Update(rows[i], device == previousDevice ? string.Empty : device);
                previousDevice = device;
            }
        }

        private static Color Mix(Color from, Color to, double amount)
        {
            return Color.FromRgb(
                (byte)Math.Round(from.R + ((to.R - from.R) * amount)),
                (byte)Math.Round(from.G + ((to.G - from.G) * amount)),
                (byte)Math.Round(from.B + ((to.B - from.B) * amount)));
        }

        private static SolidColorBrush Frozen(Color color)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }
}
