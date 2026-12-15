using GameKit;

namespace RoyalVault.Unity
{
    // Every view the game screen is built from, handed to GameBootstrap in one piece by the scene builder.
    // The first group is required; the rest are optional and may be left null.
    public sealed class GameViews
    {
        public MachineView Machine;
        public ConsoleView Console;
        public JackpotPanelView Jackpots;
        public WinPresenter Presenter;
        public BigWinView BigWin;
        public PaytableView Paytable;
        public MessageToast Toast;
        public CharacterView[] Characters = new CharacterView[0];
        public SealMeterView SealMeter;

        public FlameClashView FlameClash;
        public ChapterCardView ChapterCard;
        public CoachMarkView CoachMarks;
        public GuardianFireView GuardianFire;
        public RelicRevealView RelicReveal;
        public GambleView Gamble;
        public TreasuryView Treasury;
    }
}
