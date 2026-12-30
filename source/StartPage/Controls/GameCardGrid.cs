using System.Collections.Generic;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace LandingPage.Controls
{
    // Step 26.2 (owner report: scrolling a cover grid stutters): while a program listens to Windows accessibility events, WPF
    // reports every text and picture of every new card. A card is one item with the name of its game instead.
    public sealed class GameCardGrid : Grid
    {
        protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

        private sealed class Peer : FrameworkElementAutomationPeer
        {
            public Peer(GameCardGrid owner) : base(owner) { }
            protected override List<AutomationPeer> GetChildrenCore() => null;
            protected override string GetClassNameCore() => "GameCard";
            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
            protected override string GetNameCore() => ((Owner as GameCardGrid)?.DataContext as Models.GameModel)?.Game?.Name ?? string.Empty;
        }
    }
}
