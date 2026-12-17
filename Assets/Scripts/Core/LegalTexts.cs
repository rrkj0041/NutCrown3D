namespace NutCrown.Core
{
    /// <summary>
    /// In-game fallback texts shown when no Privacy Policy / Terms URL is configured in
    /// GameConfig. These are TEMPLATES: replace them (or set the URLs) with documents that
    /// match your studio, your ad SDK configuration and the stores you publish to.
    /// </summary>
    public static class LegalTexts
    {
        public const string PrivacyPolicy =
            "<b>Privacy Policy (template)</b>\n\n" +
            "Nut Crown 3D stores your game progress (levels, stars, coins and settings) only on this device. " +
            "We do not ask for an account and we do not collect your name, email address or contacts.\n\n" +
            "<b>Advertising</b>\nIf advertising is enabled in this build, an advertising partner (for example Google AdMob) " +
            "may collect device identifiers and usage data to show and measure ads, as described in that partner's own privacy policy. " +
            "Where required by law you will be asked for consent first, and you can change your choice in your device settings.\n\n" +
            "<b>Children</b>\nConfigure your ad partner for child-directed treatment if your audience includes children.\n\n" +
            "<b>Deleting your data</b>\nUninstalling the game deletes all locally stored progress.\n\n" +
            "<b>Contact</b>\nReplace this paragraph with your studio's contact address before publishing.";

        public const string Terms =
            "<b>Terms & Conditions (template)</b>\n\n" +
            "Nut Crown 3D is provided for personal entertainment. Coins and other in-game items have no monetary value, " +
            "cannot be exchanged for real money and may be adjusted to keep the game fair.\n\n" +
            "Do not attempt to modify the game, its save data or its network traffic to obtain rewards.\n\n" +
            "The game is provided \"as is\" without warranties of any kind. Features may change in updates.\n\n" +
            "Replace this template with terms reviewed for your jurisdiction before publishing.";
    }
}
