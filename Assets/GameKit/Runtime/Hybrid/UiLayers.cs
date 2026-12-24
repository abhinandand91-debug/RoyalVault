namespace GameKit
{
    // One table of sort orders for uGUI canvases and UI Toolkit panel settings, so the two systems draw and take
    // input in a single stack. Steps of 100 leave room for an element just above its layer (Hud + 1).
    public static class UiLayers
    {
        public const int Background = 0;
        public const int Machine = 100;
        public const int Hud = 200;
        public const int Fx = 300;
        public const int Overlay = 400;
        public const int Modal = 500;
        public const int Toast = 600;
    }
}
