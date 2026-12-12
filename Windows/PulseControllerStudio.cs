using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;
using HidSharp;

[Serializable]
public class ControllerProfile
{
    public string Name = "Standart";
    public string OutputMode = "Xbox 360 denetleyicisi";
    public string[] Mappings = new string[0];
    public int Sensitivity = 50;
    public int DeadZone = 8;
    public int Rumble = 70;
    public int TriggerResistance = 55;
    public string LedColor = "#758CFF";
    public string LightingScene = "Sabit";
    public List<KeyboardBinding> KeyboardBindings = new List<KeyboardBinding>();
    public string MappingInputType = "Klavye";
    public string MappingOutputType = "Xbox";
    public List<string> ConfiguredMappingRoutes = new List<string>();
    public ControllerProfile() { }
}

[Serializable]
public class KeyboardBinding
{
    public string InputType = "Klavye";
    public string Key = "";
    public string OutputType = "Kontrolcü";
    public string Action = "";
    public KeyboardBinding() { }
    public KeyboardBinding(string key, string action) { InputType = "Klavye"; Key = key; OutputType = "Kontrolcü"; Action = action; }
    public KeyboardBinding(string inputType, string key, string outputType, string action) { InputType = inputType; Key = key; OutputType = outputType; Action = action; }
}

[Serializable]
public class ProfileStore
{
    public string ActiveProfile = "Standart";
    public List<ControllerProfile> Profiles = new List<ControllerProfile>();
    public ProfileStore() { }
}

public class RoundedPanel : Panel
{
    public int CornerRadius = 15;
    public RoundedPanel() { DoubleBuffered = true; }
    GraphicsPath MakePath(Rectangle r, int radius)
    {
        int d = Math.Max(2, radius * 2); GraphicsPath p = new GraphicsPath();
        p.AddArc(r.Left, r.Top, d, d, 180, 90); p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
    }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e); if (Width < 2 || Height < 2) return; if (Region != null) Region.Dispose();
        using (GraphicsPath p = MakePath(new Rectangle(0, 0, Width - 1, Height - 1), CornerRadius)) Region = new Region(p);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath p = MakePath(new Rectangle(0, 0, Width - 1, Height - 1), CornerRadius))
        using (Pen pen = new Pen(Color.FromArgb(48, 58, 76), 1F)) e.Graphics.DrawPath(pen, p);
    }
}

public class RoundedButton : Button
{
    public int CornerRadius = 9;
    public RoundedButton() { FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; UseVisualStyleBackColor = false; Cursor = Cursors.Hand; }
    GraphicsPath MakePath(Rectangle r, int radius)
    {
        int d = Math.Max(2, radius * 2); GraphicsPath p = new GraphicsPath();
        p.AddArc(r.Left, r.Top, d, d, 180, 90); p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
    }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e); if (Width < 2 || Height < 2) return; if (Region != null) Region.Dispose();
        using (GraphicsPath path = MakePath(new Rectangle(0, 0, Width - 1, Height - 1), CornerRadius)) Region = new Region(path);
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent == null ? Color.Transparent : Parent.BackColor);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color bg = Enabled ? BackColor : Color.FromArgb(42, 47, 58);
        using (GraphicsPath path = MakePath(new Rectangle(0, 0, Width - 1, Height - 1), CornerRadius))
        using (SolidBrush fill = new SolidBrush(bg)) e.Graphics.FillPath(fill, path);
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(8, 0, Width - 16, Height), Enabled ? ForeColor : Color.Gray,
            (TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter) | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}

public class PulseLogoControl : Control
{
    public PulseLogoControl() { Size = new Size(48, 48); MinimumSize = Size; MaximumSize = Size; DoubleBuffered = true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = new Rectangle(2, 2, Width - 4, Height - 4); int d = 14;
        using (GraphicsPath path = new GraphicsPath())
        {
            path.AddArc(r.Left, r.Top, d, d, 180, 90); path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90); path.CloseFigure();
            using (LinearGradientBrush fill = new LinearGradientBrush(r, Color.FromArgb(44, 61, 101), Color.FromArgb(25, 34, 58), 35F)) g.FillPath(fill, path);
            using (Pen border = new Pen(Color.FromArgb(75, 108, 170), 1.4F)) g.DrawPath(border, path);
        }
        using (Pen pulse = new Pen(Color.FromArgb(132, 220, 255), 2.7F))
        {
            pulse.StartCap = LineCap.Round; pulse.EndCap = LineCap.Round; pulse.LineJoin = LineJoin.Round;
            g.DrawLines(pulse, new Point[] { new Point(8, 26), new Point(14, 26), new Point(18, 19), new Point(22, 33), new Point(27, 22), new Point(31, 26), new Point(39, 26) });
        }
        using (SolidBrush dot = new SolidBrush(Color.FromArgb(180, 194, 255))) { g.FillEllipse(dot, 34, 13, 3, 3); g.FillEllipse(dot, 39, 17, 3, 3); }
    }
}

public class PulseForm : Form
{
    static readonly Color Bg = Color.FromArgb(9, 12, 18);
    static readonly Color PanelColor = Color.FromArgb(16, 20, 29);
    static readonly Color Panel2 = Color.FromArgb(22, 27, 38);
    static readonly Color Line = Color.FromArgb(38, 45, 58);
    static readonly Color Muted = Color.FromArgb(139, 149, 169);
    static readonly Color Accent = Color.FromArgb(92, 164, 255);
    static readonly string[] Sources = new string[] { "Kare", "Çarpı", "Daire", "Üçgen", "L1", "R1", "L2", "R2", "L3", "R3", "Options", "Create" };
    static readonly string[] Targets = new string[] {
        "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "D-pad yukarı", "D-pad aşağı", "D-pad sol", "D-pad sağ",
        "Sol çubuk yukarı", "Sol çubuk aşağı", "Sol çubuk sol", "Sol çubuk sağ",
        "Sağ çubuk yukarı", "Sağ çubuk aşağı", "Sağ çubuk sol", "Sağ çubuk sağ",
        "Sol çubuk basışı", "Sağ çubuk basışı", "Görünüm", "Menü", "Devre dışı"
    };
    static readonly string[] MappingInputTypes = new string[] { "Klavye", "Klavye + Fare", "PlayStation", "Xbox" };
    static readonly string[] MappingOutputTypes = new string[] { "PlayStation", "Xbox", "Klavye" };
    static readonly string[] ControllerInputs = new string[] {
        "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "D-pad yukarı", "D-pad aşağı", "D-pad sol", "D-pad sağ",
        "Sol çubuk yukarı", "Sol çubuk aşağı", "Sol çubuk sol", "Sol çubuk sağ", "Sağ çubuk yukarı", "Sağ çubuk aşağı",
        "Sağ çubuk sol", "Sağ çubuk sağ", "Sol çubuk basışı", "Sağ çubuk basışı", "Görünüm", "Menü"
    };
    static readonly string[] KeyboardKeys = new string[] { "W", "A", "S", "D", "Space", "E", "Q", "R", "F", "G", "LeftShift", "LeftCtrl", "LeftAlt", "Tab", "Enter", "Up", "Down", "Left", "Right", "I", "J", "K", "L", "C", "V", "1", "2", "3", "4", "None" };
    static readonly string[] MouseInputs = new string[] { "Fare sol tık", "Fare sağ tık", "Fare orta tık", "Fare yan tuş 1", "Fare yan tuş 2", "Fare tekerlek yukarı", "Fare tekerlek aşağı", "Fare hareketi sol", "Fare hareketi sağ", "Fare hareketi yukarı", "Fare hareketi aşağı" };
    static readonly string[] CanonicalControllerInputs = new string[] {
        "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "D-pad yukarı", "D-pad aşağı", "D-pad sol", "D-pad sağ",
        "Sol çubuk yukarı", "Sol çubuk aşağı", "Sol çubuk sol", "Sol çubuk sağ", "Sağ çubuk yukarı", "Sağ çubuk aşağı",
        "Sağ çubuk sol", "Sağ çubuk sağ", "Sol çubuk basışı", "Sağ çubuk basışı", "Görünüm", "Menü"
    };
    static readonly string[] Modes = new string[] { "Xbox Series X|S uyumlu denetleyici", "Xbox 360 denetleyicisi", "PlayStation 4 · sanal DualShock 4", "PlayStation 5 · sanal DualSense", "Fiziksel denetleyici · dönüştürme yok" };
    ProfileStore store;
    ControllerProfile Active { get { return store.Profiles.Find(p => p.Name == store.ActiveProfile) ?? store.Profiles[0]; } }
    string configPath;
    ComboBox profileBox;
    ComboBox mappingInputTypeBox, mappingOutputTypeBox;
    DataGridView mappingGrid;
    List<KeyboardBinding> visibleMappingBindings = new List<KeyboardBinding>();
    bool rebuildingMappingRoute;
    Panel pageHost, sidebarPanel;
    Label pageTitle, statusLabel;
    Label controllerStatusLabel;
    Label lightingStatusLabel;
    System.Windows.Forms.Timer controllerPollTimer;
    System.Windows.Forms.Timer outputTimer;
    System.Windows.Forms.Timer lightingTimer;
    Label outputStatusLabel;
    Button outputButton;
    string viiperPath;
    string firstRunMarkerPath;
    Process viiperInstallerProcess;
    Form firstRunDialog;
    Label firstRunStatus;
    Button firstRunDoneButton;
    double lightingPhase;
    TcpClient outputClient;
    NetworkStream outputStream;
    string outputBusId, outputDeviceId, outputDeviceType;
    bool outputRunning;
    IntPtr keyboardHook = IntPtr.Zero;
    IntPtr mouseHook = IntPtr.Zero;
    KeyboardHookProc keyboardHookProc;
    MouseHookProc mouseHookProc;
    HashSet<string> pressedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    Dictionary<string, DateTime> mousePulseExpirations = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
    HashSet<string> pressedControllerInputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    HashSet<string> sentKeyboardOutputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    List<uint> sourceXInputIndexes = new List<uint>();
    HashSet<string> initialRawControllerPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    DateTime outputStartedAt, nextOutputProbeAt = DateTime.MinValue;
    bool outputDeviceConnected, outputConnectionWarningShown, outputControllerExpected;
    Point lastMousePoint;
    bool hasLastMousePoint;

    [StructLayout(LayoutKind.Sequential)]
    struct LowLevelKeyboardData { public uint VirtualKey; public uint ScanCode; public uint Flags; public uint Time; public IntPtr ExtraInfo; }
    [StructLayout(LayoutKind.Sequential)]
    struct LowLevelMouseData { public Point Point; public uint MouseData; public uint Flags; public uint Time; public IntPtr ExtraInfo; }
    delegate IntPtr KeyboardHookProc(int code, IntPtr message, IntPtr data);
    delegate IntPtr MouseHookProc(int code, IntPtr message, IntPtr data);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int hookId, KeyboardHookProc callback, IntPtr module, uint threadId);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int hookId, MouseHookProc callback, IntPtr module, uint threadId);
    [DllImport("user32.dll", SetLastError = true)] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
    [DllImport("kernel32.dll", CharSet = CharSet.Auto)] static extern IntPtr GetModuleHandle(string moduleName);
    [DllImport("user32.dll", SetLastError = true)] static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, UIntPtr extraInfo);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [StructLayout(LayoutKind.Sequential)]
    struct RawInputDeviceListEntry { public IntPtr Handle; public uint Type; }
    [StructLayout(LayoutKind.Sequential, Size = 32)]
    struct RawInputDeviceInfo { public uint Size; public uint Type; public uint VendorId; public uint ProductId; public uint Version; public ushort UsagePage; public ushort Usage; }
    [StructLayout(LayoutKind.Sequential)]
    struct XInputGamepad { public ushort Buttons; public byte LeftTrigger; public byte RightTrigger; public short LX; public short LY; public short RX; public short RY; }
    [StructLayout(LayoutKind.Sequential)]
    struct XInputState { public uint PacketNumber; public XInputGamepad Gamepad; }
    [StructLayout(LayoutKind.Sequential)]
    struct JoyInfoEx { public uint Size, Flags, X, Y, Z, R, U, V, Buttons, ButtonNumber, Pov, Reserved1, Reserved2; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct JoyCaps
    {
        public ushort ManufacturerId, ProductId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string ProductName;
        public uint XMin, XMax, YMin, YMax, ZMin, ZMax, ButtonCount, PeriodMin, PeriodMax;
        public uint RMin, RMax, UMin, UMax, VMin, VMax, Capabilities, MaxAxes, AxisCount, MaxButtons;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string RegistryKey;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string DriverName;
    }
    [DllImport("user32.dll", SetLastError = true)] static extern uint GetRawInputDeviceList(IntPtr list, ref uint count, uint size);
    [DllImport("user32.dll", SetLastError = true)] static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, IntPtr data, ref uint size);
    [DllImport("user32.dll", SetLastError = true)] static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, ref RawInputDeviceInfo data, ref uint size);
    [DllImport("user32.dll", SetLastError = true)] static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, StringBuilder data, ref uint size);
    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern uint XInputGetState(uint index, out XInputState state);
    [DllImport("winmm.dll", EntryPoint = "joyGetNumDevs")] static extern uint JoyGetNumDevs();
    [DllImport("winmm.dll", EntryPoint = "joyGetDevCapsW", CharSet = CharSet.Unicode)] static extern uint JoyGetDevCaps(UIntPtr id, out JoyCaps caps, uint size);
    [DllImport("winmm.dll", EntryPoint = "joyGetPosEx")] static extern uint JoyGetPosEx(uint id, ref JoyInfoEx info);

    public PulseForm()
    {
        try { this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Text = "Pulse Controller Studio"; MinimumSize = new Size(980, 700); Size = new Size(1180, 820);
        StartPosition = FormStartPosition.CenterScreen; BackColor = Bg; ForeColor = Color.FromArgb(237, 240, 247);
        Font = new Font("Segoe UI", 9F); FormBorderStyle = FormBorderStyle.Sizable;
        configPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PulseControllerStudio", "profiles.xml");
        viiperPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VIIPER", "viiper.exe");
        firstRunMarkerPath = Path.Combine(Path.GetDirectoryName(configPath), "first-run-complete");
        LoadStore(); BuildShell(); ShowPage("Kontrol merkezi");
        controllerPollTimer = new System.Windows.Forms.Timer(); controllerPollTimer.Interval = 1500;
        controllerPollTimer.Tick += delegate { UpdateControllerStatus(); }; controllerPollTimer.Start();
        FormClosed += delegate { StopPadOutput(); if (controllerPollTimer != null) controllerPollTimer.Stop(); };
    }

    void LoadStore()
    {
        try { if (File.Exists(configPath)) { using (FileStream f = File.OpenRead(configPath)) store = (ProfileStore)new XmlSerializer(typeof(ProfileStore)).Deserialize(f); } }
        catch { store = null; }
        if (store == null || store.Profiles == null || store.Profiles.Count == 0) {
            store = new ProfileStore(); store.Profiles.Add(NewProfile("Standart")); store.ActiveProfile = "Standart"; SaveStore();
        }
        foreach (ControllerProfile p in store.Profiles) Normalize(p);
        SaveStore();
    }
    ControllerProfile NewProfile(string name)
    {
        ControllerProfile p = new ControllerProfile(); p.Name = name; p.OutputMode = Modes[1]; p.Mappings = (string[])Sources.Clone();
        p.MappingInputType = "Klavye"; p.MappingOutputType = "Xbox"; p.KeyboardBindings = DefaultKeyboardBindings("Klavye", "Xbox");
        p.ConfiguredMappingRoutes.Add(RouteKey("Klavye", "Xbox")); EnsureAllMappingRoutes(p); return p;
    }
    void Normalize(ControllerProfile p)
    {
        if (p.Mappings == null || p.Mappings.Length != Sources.Length) p.Mappings = (string[])Sources.Clone();
        if (p.KeyboardBindings == null) p.KeyboardBindings = new List<KeyboardBinding>();
        if (p.ConfiguredMappingRoutes == null) p.ConfiguredMappingRoutes = new List<string>();
        if (String.IsNullOrEmpty(p.MappingInputType)) p.MappingInputType = "Klavye";
        if (p.MappingInputType == "Kontrolcü") p.MappingInputType = "Xbox";
        if (String.IsNullOrEmpty(p.MappingOutputType)) p.MappingOutputType = "Xbox";
        if (p.MappingOutputType == "Kontrolcü") p.MappingOutputType = "Xbox";
        foreach (KeyboardBinding binding in p.KeyboardBindings)
        {
            if (String.IsNullOrEmpty(binding.InputType)) binding.InputType = "Klavye";
            if (binding.InputType == "Kontrolcü") binding.InputType = "Xbox";
            if (String.IsNullOrEmpty(binding.OutputType) || binding.OutputType == "Kontrolcü") binding.OutputType = "Xbox";
            if (binding.InputType != "Klavye") binding.Key = Regex.Replace(binding.Key ?? "", "^K[1-4]:", "", RegexOptions.IgnoreCase);
            if (!p.ConfiguredMappingRoutes.Contains(RouteKey(binding.InputType, binding.OutputType))) p.ConfiguredMappingRoutes.Add(RouteKey(binding.InputType, binding.OutputType));
        }
        if (!MappingInputTypes.Contains(p.MappingInputType)) p.MappingInputType = "Klavye";
        if (!MappingOutputTypes.Contains(p.MappingOutputType)) p.MappingOutputType = "Xbox";
        EnsureAllMappingRoutes(p);
        if (String.IsNullOrEmpty(p.OutputMode)) p.OutputMode = Modes[1];
        if (String.IsNullOrEmpty(p.LightingScene)) p.LightingScene = "Sabit";
    }
    static string RouteKey(string inputType, string outputType) { return inputType + "|" + outputType; }
    static string ControllerControlName(string type, string canonical)
    {
        if (type != "PlayStation") return canonical;
        switch (canonical)
        {
            case "A": return "Çarpı"; case "B": return "Daire"; case "X": return "Kare"; case "Y": return "Üçgen";
            case "LB": return "L1"; case "RB": return "R1"; case "LT": return "L2"; case "RT": return "R2";
            case "Görünüm": return "Create / Share"; case "Menü": return "Options";
            case "Sol çubuk basışı": return "L3"; case "Sağ çubuk basışı": return "R3";
            default: return canonical;
        }
    }
    static string CanonicalControl(string type, string name)
    {
        if (type == "PlayStation")
        {
            switch (name) { case "Çarpı": return "A"; case "Daire": return "B"; case "Kare": return "X"; case "Üçgen": return "Y";
                case "L1": return "LB"; case "R1": return "RB"; case "L2": return "LT"; case "R2": return "RT";
                case "Create / Share": return "Görünüm"; case "Options": return "Menü"; case "L3": return "Sol çubuk basışı"; case "R3": return "Sağ çubuk basışı"; }
        }
        return name;
    }
    static string[] ControlNames(string type)
    {
        List<string> result = new List<string>(); foreach (string control in CanonicalControllerInputs) result.Add(ControllerControlName(type, control)); return result.ToArray();
    }
    List<KeyboardBinding> DefaultKeyboardBindings(string inputType, string outputType)
    {
        List<KeyboardBinding> result = new List<KeyboardBinding>();
        if (inputType == "Klavye" || inputType == "Klavye + Fare")
        {
            string[,] keyboard = { {"W","Sol çubuk yukarı"},{"S","Sol çubuk aşağı"},{"A","Sol çubuk sol"},{"D","Sol çubuk sağ"},
                {"Up","Sağ çubuk yukarı"},{"Down","Sağ çubuk aşağı"},{"Left","Sağ çubuk sol"},{"Right","Sağ çubuk sağ"},
                {"Space","A"},{"E","B"},{"Q","X"},{"R","Y"},{"LeftShift","LB"},{"LeftCtrl","LT"},{"F","RB"},{"G","RT"},
                {"Tab","Görünüm"},{"Enter","Menü"},{"I","D-pad yukarı"},{"K","D-pad aşağı"},{"J","D-pad sol"},{"L","D-pad sağ"},{"C","Sol çubuk basışı"},{"V","Sağ çubuk basışı"} };
            foreach (string[] pair in ToPairs(keyboard)) result.Add(new KeyboardBinding(inputType, pair[0], outputType, outputType == "Klavye" ? pair[0] : ControllerControlName(outputType, pair[1])));
            if (inputType == "Klavye + Fare")
            {
                string[,] mouse = { {"Fare sol tık","RT"},{"Fare sağ tık","LT"},{"Fare orta tık","RB"},{"Fare yan tuş 1","LB"},{"Fare yan tuş 2","A"},
                    {"Fare tekerlek yukarı","D-pad yukarı"},{"Fare tekerlek aşağı","D-pad aşağı"},
                    {"Fare hareketi sol","Sağ çubuk sol"},{"Fare hareketi sağ","Sağ çubuk sağ"},{"Fare hareketi yukarı","Sağ çubuk yukarı"},{"Fare hareketi aşağı","Sağ çubuk aşağı"} };
                foreach (string[] pair in ToPairs(mouse))
                {
                    string target = outputType == "Klavye" ? KeyboardForControl(pair[1]) : ControllerControlName(outputType, pair[1]);
                    result.Add(new KeyboardBinding(inputType, pair[0], outputType, target));
                }
            }
            return result;
        }
        foreach (string canonical in CanonicalControllerInputs)
        {
            string source = ControllerControlName(inputType, canonical);
            string target = outputType == "Klavye" ? KeyboardForControl(canonical) : ControllerControlName(outputType, canonical);
            result.Add(new KeyboardBinding(inputType, source, outputType, target));
        }
        return result;
    }
    static IEnumerable<string[]> ToPairs(string[,] values) { for (int i = 0; i < values.GetLength(0); i++) yield return new string[] { values[i,0], values[i,1] }; }
    static string KeyboardForControl(string canonical)
    {
        switch (canonical) { case "Sol çubuk yukarı": return "W"; case "Sol çubuk aşağı": return "S"; case "Sol çubuk sol": return "A"; case "Sol çubuk sağ": return "D";
            case "Sağ çubuk yukarı": return "Up"; case "Sağ çubuk aşağı": return "Down"; case "Sağ çubuk sol": return "Left"; case "Sağ çubuk sağ": return "Right";
            case "A": return "Space"; case "B": return "E"; case "X": return "Q"; case "Y": return "R"; case "LB": return "LeftShift"; case "LT": return "LeftCtrl"; case "RB": return "F"; case "RT": return "G";
            case "Görünüm": return "Tab"; case "Menü": return "Enter"; case "D-pad yukarı": return "I"; case "D-pad aşağı": return "K"; case "D-pad sol": return "J"; case "D-pad sağ": return "L";
            case "Sol çubuk basışı": return "C"; case "Sağ çubuk basışı": return "V"; default: return "None"; }
    }
    void EnsureMappingRoute(ControllerProfile profile, string inputType, string outputType)
    {
        string route = RouteKey(inputType, outputType);
        bool hasBindings = profile.KeyboardBindings.Exists(binding => binding.InputType == inputType && binding.OutputType == outputType);
        if (!hasBindings) profile.KeyboardBindings.AddRange(DefaultKeyboardBindings(inputType, outputType));
        if (!profile.ConfiguredMappingRoutes.Contains(route)) profile.ConfiguredMappingRoutes.Add(route);
    }
    void EnsureAllMappingRoutes(ControllerProfile profile)
    {
        foreach (string inputType in MappingInputTypes)
            foreach (string outputType in new string[] { "Klavye", "PlayStation", "Xbox" })
                EnsureMappingRoute(profile, inputType, outputType);
    }
    static bool IsKeyboardMouseInputType(string inputType) { return inputType == "Klavye" || inputType == "Klavye + Fare"; }
    List<KeyboardBinding> CurrentRouteBindings() { return Active.KeyboardBindings.FindAll(b => b.InputType == Active.MappingInputType && b.OutputType == Active.MappingOutputType); }
    void SaveStore()
    {
        try { string dir = Path.GetDirectoryName(configPath); if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); using (FileStream f = File.Create(configPath)) new XmlSerializer(typeof(ProfileStore)).Serialize(f, store); }
        catch (Exception ex) { MessageBox.Show("Profil kaydedilemedi: " + ex.Message, "Pulse", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    void BuildShell()
    {
        Panel sidebar = new Panel(); sidebarPanel = sidebar; sidebar.Dock = DockStyle.Left; sidebar.Width = 228; sidebar.BackColor = Color.FromArgb(12, 15, 22); sidebar.Padding = new Padding(14);
        string[] pages = new string[] { "Kontrol merkezi", "Tuş atamaları", "Adaptif tetikler", "Işıklandırma", "Titreşim ve ses" };
        // Docked controls are inserted from the bottom upward so branding stays at the top.
        for (int i = pages.Length - 1; i >= 0; i--) { string page = pages[i]; Button b = new RoundedButton(); b.Tag = page; b.Text = "  ◈   " + page; b.Dock = DockStyle.Top; b.Height = 44; b.TextAlign = ContentAlignment.MiddleLeft; b.BackColor = Color.FromArgb(12, 15, 22); b.ForeColor = Color.FromArgb(174, 182, 199); b.Font = new Font("Segoe UI", 9F, FontStyle.Bold); b.Click += delegate(object sender, EventArgs e) { ShowPage((string)((Button)sender).Tag); }; sidebar.Controls.Add(b); }
        Label sect = new Label(); sect.Text = "ÇALIŞMA ALANI"; sect.ForeColor = Color.FromArgb(105, 115, 135); sect.Font = new Font("Segoe UI", 8F, FontStyle.Bold); sect.Height = 34; sect.TextAlign = ContentAlignment.MiddleLeft; sect.Dock = DockStyle.Top; sidebar.Controls.Add(sect);
        Panel brand = new Panel(); brand.Height = 78; brand.Dock = DockStyle.Top; brand.BackColor = sidebar.BackColor;
        PulseLogoControl logo = new PulseLogoControl(); logo.Location = new Point(2, 9); brand.Controls.Add(logo);
        Label brandText = new Label(); brandText.Text = "PULSE\nCONTROLLER STUDIO"; brandText.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold); brandText.ForeColor = Color.White; brandText.Location = new Point(59, 10); brandText.Size = new Size(140, 48); brand.Controls.Add(brandText); sidebar.Controls.Add(brand);
        Panel foot = new Panel(); foot.Dock = DockStyle.Bottom; foot.Height = 74; foot.Padding = new Padding(10); foot.BackColor = PanelColor; Label footText = new Label(); footText.Text = "●  Kol durumu kontrol merkezinde\n     Profiller bu bilgisayarda saklanır"; footText.ForeColor = Muted; footText.Dock = DockStyle.Fill; footText.Font = new Font("Segoe UI", 8F); foot.Controls.Add(footText); sidebar.Controls.Add(foot);

        Panel right = new Panel(); right.Dock = DockStyle.Fill; right.BackColor = Bg;
        Panel header = new Panel(); header.Dock = DockStyle.Top; header.Height = 58; header.Padding = new Padding(25, 18, 25, 10); header.BackColor = Bg; right.Controls.Add(header);
        Label crumb = new Label(); crumb.Text = "DENETLEYİCİ   /   YEREL PROFİL"; crumb.ForeColor = Muted; crumb.Dock = DockStyle.Left; crumb.Width = 340; crumb.Font = new Font("Segoe UI", 8F, FontStyle.Bold); header.Controls.Add(crumb);
        Label badge = new Label(); badge.Text = "WINDOWS  ·  PULSE STUDIO"; badge.ForeColor = Muted; badge.TextAlign = ContentAlignment.MiddleRight; badge.Dock = DockStyle.Right; badge.Width = 250; badge.Font = new Font("Segoe UI", 8F, FontStyle.Bold); header.Controls.Add(badge);
        pageHost = new Panel(); pageHost.Dock = DockStyle.Fill; pageHost.AutoScroll = true; pageHost.Padding = new Padding(24, 16, 24, 24); right.Controls.Add(pageHost);
        statusLabel = new Label(); statusLabel.Dock = DockStyle.Bottom; statusLabel.Height = 25; statusLabel.Padding = new Padding(28, 5, 0, 0); statusLabel.ForeColor = Muted; statusLabel.Text = "Pulse Controller Studio · profil verileri bu Windows hesabında saklanır"; right.Controls.Add(statusLabel);
        Controls.Add(right); Controls.Add(sidebar);
        ResizeEnd += delegate { if (pageTitle != null) ShowPage(pageTitle.Text); };
        Shown += delegate
        {
            ShowPage("Kontrol merkezi");
            BeginInvoke((MethodInvoker)delegate { if (!IsDisposed) RunFirstLaunchSetup(); });
        };
    }

    void ShowPage(string name)
    {
        pageHost.Controls.Clear(); int x = 24; int w = Math.Max(620, pageHost.ClientSize.Width - 48);
        foreach (Control c in sidebarPanel.Controls) { Button b = c as Button; if (b != null && b.Tag != null) { bool selected = (string)b.Tag == name; b.BackColor = selected ? Color.FromArgb(34, 43, 61) : Color.FromArgb(12, 15, 22); b.ForeColor = selected ? Color.White : Color.FromArgb(174, 182, 199); } }
        pageTitle = new Label(); pageTitle.Text = name; pageTitle.Font = new Font("Segoe UI", 23F, FontStyle.Bold); pageTitle.AutoSize = true; pageTitle.Location = new Point(x, 18); pageHost.Controls.Add(pageTitle);
        Label desc = new Label(); desc.Text = name == "Tuş atamaları" ? "Düğme eşlemelerini düzenle; her profil kendi atamalarını saklar." : "Denetleyici profillerini ve oyun çıkışını yapılandır."; desc.ForeColor = Muted; desc.AutoSize = true; desc.Location = new Point(x + 2, 63); pageHost.Controls.Add(desc);
        if (name == "Tuş atamaları") BuildMappings();
        else if (name == "Adaptif tetikler") BuildTuning(true);
        else if (name == "Işıklandırma") BuildLighting();
        else if (name == "Titreşim ve ses") BuildTuning(false);
        else BuildDashboard();
    }

    Panel Card(string title, int x, int y, int w, int h, Control parent)
    {
        Panel p = new RoundedPanel(); p.Location = new Point(x, y); p.Size = new Size(w, h); p.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; p.BackColor = PanelColor;
        Label l = new Label(); l.Text = title; l.Location = new Point(17, 13); l.AutoSize = true; l.Font = new Font("Segoe UI", 10F, FontStyle.Bold); l.ForeColor = Color.FromArgb(231, 235, 245); p.Controls.Add(l); parent.Controls.Add(p); return p;
    }
    Label TextLabel(string text, int x, int y, Control parent, bool muted)
    { Label l = new Label(); l.Text = text; l.Location = new Point(x, y); l.AutoSize = true; l.ForeColor = muted ? Muted : Color.FromArgb(226, 231, 241); parent.Controls.Add(l); return l; }
    Button ActionButton(string text, int x, int y, int w, Control parent, bool primary)
    { Button b = new RoundedButton(); b.Text = text; b.Location = new Point(x, y); b.Size = new Size(w, 36); b.BackColor = primary ? Accent : Panel2; b.ForeColor = primary ? Bg : Color.White; b.Font = new Font("Segoe UI", 9F, FontStyle.Bold); parent.Controls.Add(b); return b; }
    void RefreshProfiles()
    {
        if (profileBox == null || profileBox.IsDisposed) return; profileBox.Items.Clear(); foreach (ControllerProfile p in store.Profiles) profileBox.Items.Add(p.Name); profileBox.SelectedItem = store.ActiveProfile;
    }
    void BuildProfileControls(Panel parent, int y)
    {
        TextLabel("Aktif profil", 18, y, parent, true);
        int parentWidth = parent.ClientSize.Width > 0 ? parent.ClientSize.Width : 900;
        profileBox = new ComboBox(); profileBox.DropDownStyle = ComboBoxStyle.DropDownList; profileBox.Location = new Point(18, y + 24); profileBox.Size = new Size(Math.Max(180, Math.Min(360, parentWidth - 480)), 32); profileBox.BackColor = Panel2; profileBox.ForeColor = Color.White; profileBox.FlatStyle = FlatStyle.Flat; profileBox.DrawMode = DrawMode.OwnerDrawFixed; profileBox.ItemHeight = 25;
        profileBox.DrawItem += DrawComboItem; foreach (ControllerProfile p in store.Profiles) profileBox.Items.Add(p.Name); profileBox.SelectedItem = store.ActiveProfile;
        profileBox.SelectedIndexChanged += delegate { if (profileBox.SelectedItem == null) return; if (outputRunning) StopPadOutput(); store.ActiveProfile = profileBox.SelectedItem.ToString(); SaveStore(); ShowPage(pageTitle.Text); };
        parent.Controls.Add(profileBox);
        parent.Controls.Add(profileBox); int bx = profileBox.Right + 12;
        Button add = ActionButton("+ Yeni profil", bx, y + 23, 112, parent, false); add.Click += delegate { string n = Prompt("Yeni profil adı", "Yeni profil"); if (String.IsNullOrWhiteSpace(n)) return; n = n.Trim(); if (store.Profiles.Exists(p => p.Name.Equals(n, StringComparison.OrdinalIgnoreCase))) { MessageBox.Show("Bu profil adı zaten kullanılıyor."); return; } store.Profiles.Add(NewProfile(n)); store.ActiveProfile = n; SaveStore(); ShowPage(pageTitle.Text); };
        Button save = ActionButton("Kaydet", bx + 120, y + 23, 92, parent, true); save.Click += delegate { SaveStore(); statusLabel.Text = "Profil kaydedildi: " + Active.Name; };
        Button del = ActionButton("Sil", bx + 220, y + 23, 66, parent, false); del.Click += delegate { if (store.Profiles.Count <= 1) { MessageBox.Show("En az bir profil kalmalı."); return; } store.Profiles.Remove(Active); store.ActiveProfile = store.Profiles[0].Name; SaveStore(); ShowPage(pageTitle.Text); };
    }
    void DrawComboItem(object sender, DrawItemEventArgs e)
    {
        e.DrawBackground(); if (e.Index < 0) return; using (Brush b = new SolidBrush(Panel2)) e.Graphics.FillRectangle(b, e.Bounds);
        TextRenderer.DrawText(e.Graphics, ((ComboBox)sender).Items[e.Index].ToString(), new Font("Segoe UI", 9F), e.Bounds, Color.FromArgb(235, 239, 248), TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        e.DrawFocusRectangle();
    }
    void StyleCombo(ComboBox box)
    {
        box.DropDownStyle = ComboBoxStyle.DropDownList; box.BackColor = Panel2; box.ForeColor = Color.White; box.FlatStyle = FlatStyle.Flat; box.DrawMode = DrawMode.OwnerDrawFixed; box.ItemHeight = 25; box.DrawItem += DrawComboItem;
    }
    string Prompt(string title, string initial)
    {
        Form f = new Form(); f.Text = title; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.StartPosition = FormStartPosition.CenterParent; f.ClientSize = new Size(340, 120); f.BackColor = PanelColor; f.ForeColor = Color.White; f.MaximizeBox = false; f.MinimizeBox = false;
        TextBox box = new TextBox(); box.Text = initial; box.Location = new Point(15, 15); box.Width = 310; f.Controls.Add(box); Button ok = new Button(); ok.Text = "Oluştur"; ok.DialogResult = DialogResult.OK; ok.Location = new Point(225, 65); f.Controls.Add(ok); f.AcceptButton = ok; return f.ShowDialog(this) == DialogResult.OK ? box.Text : null;
    }
    void BuildDashboard()
    {
        int x = 24; int w = Math.Max(620, pageHost.ClientSize.Width - 48);
        Panel profile = Card("PROFİLİN", x, 105, w, 122, pageHost); BuildProfileControls(profile, 37);
        Panel connection = Card("BAĞLI KONTROLCÜ", x, 245, w, 104, pageHost);
        controllerStatusLabel = TextLabel("● Denetleyiciler aranıyor…", 18, 50, connection, false); controllerStatusLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold); controllerStatusLabel.Size = new Size(w - 165, 32); controllerStatusLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        Button refresh = ActionButton("Yenile", w - 132, 45, 112, connection, false); refresh.Anchor = AnchorStyles.Top | AnchorStyles.Right; refresh.Click += delegate { UpdateControllerStatus(); };
        UpdateControllerStatus();
        Panel quick = Card("HIZLI AYARLAR", x, 365, w, 183, pageHost); BuildQuickSettings(quick, w);
        Label footer = TextLabel("Klavye ve XInput kontrolcü girişlerini seçili tuş atamalarına göre yönlendir.", x + 2, 564, pageHost, true); footer.AutoSize = false; footer.Size = new Size(w - 10, 32);
    }

    List<string> DetectControllers()
    {
        List<string> found = new List<string>(); int xinputCount = 0;
        for (uint i = 0; i < 4; i++) { try { XInputState state; if (XInputGetState(i, out state) == 0) { found.Add("Xbox / XInput denetleyicisi"); xinputCount++; } } catch { break; } }
        const uint RidiDeviceInfo = 0x2000000B, RidiDeviceName = 0x20000007;
        uint count = 0, itemSize = (uint)Marshal.SizeOf(typeof(RawInputDeviceListEntry));
        try
        {
            if (GetRawInputDeviceList(IntPtr.Zero, ref count, itemSize) == UInt32.MaxValue || count == 0) return found;
            IntPtr buffer = Marshal.AllocHGlobal((int)(itemSize * count));
            try
            {
                uint actual = GetRawInputDeviceList(buffer, ref count, itemSize); if (actual == UInt32.MaxValue) return found;
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < actual; i++)
                {
                    IntPtr entryPtr = IntPtr.Add(buffer, (int)(i * itemSize));
                    RawInputDeviceListEntry entry = (RawInputDeviceListEntry)Marshal.PtrToStructure(entryPtr, typeof(RawInputDeviceListEntry));
                    if (entry.Type != 2) continue;
                    uint dataSize = (uint)Marshal.SizeOf(typeof(RawInputDeviceInfo)); RawInputDeviceInfo info = new RawInputDeviceInfo(); info.Size = dataSize;
                    if (GetRawInputDeviceInfo(entry.Handle, RidiDeviceInfo, ref info, ref dataSize) == UInt32.MaxValue) continue;
                    if (info.UsagePage != 1 || (info.Usage != 4 && info.Usage != 5)) continue;
                    uint nameSize = 0; GetRawInputDeviceInfo(entry.Handle, RidiDeviceName, IntPtr.Zero, ref nameSize);
                    StringBuilder name = new StringBuilder((int)Math.Max(2U, nameSize + 1U)); GetRawInputDeviceInfo(entry.Handle, RidiDeviceName, name, ref nameSize);
                    string path = name.ToString().ToUpperInvariant(); string vendor = info.VendorId.ToString("X4"); string description;
                    if (vendor == "045E" && xinputCount > 0) continue;
                    if (vendor == "054C") description = "Sony PlayStation denetleyicisi";
                    else if (vendor == "045E") description = "Xbox uyumlu denetleyici";
                    else if (vendor == "057E") description = "Nintendo denetleyicisi";
                    else if (vendor == "28DE") description = "Valve / Steam denetleyicisi";
                    else description = "HID oyun denetleyicisi";
                    string transport = path.Contains("BTHENUM") || path.Contains("BTHLE") ? "Bluetooth" : "USB / HID";
                    string key = vendor + ":" + info.ProductId.ToString("X4") + ":" + transport;
                    if (seen.Add(key)) found.Add(description + " · " + transport);
                }
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
        catch { }
        return found;
    }

    HashSet<string> SnapshotRawGamepadPaths()
    {
        HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        const uint RidiDeviceInfo = 0x2000000B, RidiDeviceName = 0x20000007;
        uint count = 0, itemSize = (uint)Marshal.SizeOf(typeof(RawInputDeviceListEntry));
        try
        {
            if (GetRawInputDeviceList(IntPtr.Zero, ref count, itemSize) == UInt32.MaxValue || count == 0) return paths;
            IntPtr buffer = Marshal.AllocHGlobal((int)(itemSize * count));
            try
            {
                uint actual = GetRawInputDeviceList(buffer, ref count, itemSize);
                if (actual == UInt32.MaxValue) return paths;
                for (int i = 0; i < actual; i++)
                {
                    IntPtr entryPtr = IntPtr.Add(buffer, (int)(i * itemSize));
                    RawInputDeviceListEntry entry = (RawInputDeviceListEntry)Marshal.PtrToStructure(entryPtr, typeof(RawInputDeviceListEntry));
                    if (entry.Type != 2) continue;
                    uint dataSize = (uint)Marshal.SizeOf(typeof(RawInputDeviceInfo)); RawInputDeviceInfo info = new RawInputDeviceInfo(); info.Size = dataSize;
                    if (GetRawInputDeviceInfo(entry.Handle, RidiDeviceInfo, ref info, ref dataSize) == UInt32.MaxValue) continue;
                    if (info.UsagePage != 1 || (info.Usage != 4 && info.Usage != 5)) continue;
                    uint nameSize = 0; GetRawInputDeviceInfo(entry.Handle, RidiDeviceName, IntPtr.Zero, ref nameSize);
                    StringBuilder name = new StringBuilder((int)Math.Max(2U, nameSize + 1U));
                    if (GetRawInputDeviceInfo(entry.Handle, RidiDeviceName, name, ref nameSize) != UInt32.MaxValue && name.Length > 0) paths.Add(name.ToString());
                }
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
        catch { }
        return paths;
    }

    bool VirtualOutputControllerVisible()
    {
        if (outputDeviceType == "xbox360")
        {
            for (uint i = 0; i < 4; i++)
            {
                try { XInputState state; if (XInputGetState(i, out state) == 0 && !sourceXInputIndexes.Contains(i)) return true; }
                catch { break; }
            }
        }
        string[] identityTokens = outputDeviceType == "dualshock4"
            ? new string[] { "VID_054C&PID_05C4", "VID_054C&PID_09CC" }
            : outputDeviceType == "dualsense" ? new string[] { "VID_054C&PID_0CE6", "VID_054C&PID_0DF2" }
            : new string[0];
        if (identityTokens.Length == 0) return false;
        foreach (string path in SnapshotRawGamepadPaths())
        {
            if (initialRawControllerPaths.Contains(path)) continue;
            if (identityTokens.Any(token => path.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)) return true;
        }
        return false;
    }

    void ProbeVirtualOutputController()
    {
        if (!outputRunning || !outputControllerExpected || DateTime.Now < nextOutputProbeAt) return;
        nextOutputProbeAt = DateTime.Now.AddMilliseconds(500);
        if (VirtualOutputControllerVisible())
        {
            if (!outputDeviceConnected) { outputDeviceConnected = true; UpdateOutputUi(); }
            return;
        }
        if (!outputConnectionWarningShown && DateTime.Now - outputStartedAt >= TimeSpan.FromSeconds(3))
        {
            outputConnectionWarningShown = true;
            UpdateOutputUi();
        }
    }

    void UpdateControllerStatus()
    {
        if (controllerStatusLabel == null || controllerStatusLabel.IsDisposed) return;
        List<string> found = DetectControllers();
        if (found.Count == 0) { controllerStatusLabel.Text = "● Bağlı kol algılanmadı"; controllerStatusLabel.ForeColor = Color.FromArgb(236, 192, 112); }
        else { controllerStatusLabel.Text = "● " + String.Join("   ·   ", found.ToArray()); controllerStatusLabel.ForeColor = Color.FromArgb(112, 220, 165); }
    }
    void BuildQuickSettings(Panel p, int width)
    {
        int col = Math.Max(175, (width - 68) / 3);
        AddQuickSetting(p, "Çubuk hassasiyeti", Active.Sensitivity, 100, 18, col, delegate(int v) { Active.Sensitivity = v; });
        AddQuickSetting(p, "Ölü bölge", Active.DeadZone, 30, 30 + col, col, delegate(int v) { Active.DeadZone = v; });
        AddQuickSetting(p, "Titreşim gücü", Active.Rumble, 100, 42 + col * 2, col, delegate(int v) { Active.Rumble = v; });
    }
    void AddQuickSetting(Panel p, string title, int value, int max, int x, int width, Action<int> update)
    {
        TextLabel(title, x, 53, p, false);
        Label number = TextLabel(value + (title == "Ölü bölge" ? "%" : "%"), x, 76, p, true); number.Width = width - 12; number.TextAlign = ContentAlignment.MiddleRight;
        TrackBar slider = new TrackBar(); slider.Minimum = 0; slider.Maximum = max; slider.Value = Math.Max(0, Math.Min(max, value)); slider.TickStyle = TickStyle.None; slider.Location = new Point(x - 7, 101); slider.Size = new Size(width - 8, 48); p.Controls.Add(slider);
        slider.ValueChanged += delegate { number.Text = slider.Value + "%"; update(slider.Value); SaveStore(); };
    }
    void BuildMappings()
    {
        int x = 24; int w = Math.Max(620, pageHost.ClientSize.Width - 48); int h = Math.Max(505, pageHost.ClientSize.Height - 245);
        Panel profile = Card("PROFİLİN", x, 105, w, 112, pageHost); BuildProfileControls(profile, 32);
        Panel card = Card("GİRİŞ → ÇIKIŞ EŞLEMELERİ", x, 235, w, h, pageHost);
        Label hint = TextLabel("Klavye + Fare, PlayStation ve Xbox girişlerinde standart eşlemeler hazır gelir. Fare düğmeleri, tekerlek ve hareket yönleri de özelleştirilebilir.", 18, 40, card, true); hint.AutoSize = false; hint.Size = new Size(w - 36, 34);
        TextLabel("GİRİŞ", 18, 78, card, false); TextLabel("ÇIKIŞ", 264, 78, card, false);
        mappingInputTypeBox = RouteCombo(MappingInputTypes, 18, 99, 225, card); mappingOutputTypeBox = RouteCombo(MappingOutputTypes, 264, 99, 225, card);
        rebuildingMappingRoute = true; mappingInputTypeBox.SelectedItem = Active.MappingInputType; mappingOutputTypeBox.SelectedItem = Active.MappingOutputType; rebuildingMappingRoute = false;
        mappingInputTypeBox.SelectedIndexChanged += delegate { ChangeMappingRoute(); }; mappingOutputTypeBox.SelectedIndexChanged += delegate { ChangeMappingRoute(); };
        outputStatusLabel = TextLabel(OutputStatusText(), 18, 141, card, false); outputStatusLabel.ForeColor = outputRunning ? Color.FromArgb(112, 220, 165) : Color.FromArgb(236, 192, 112); outputStatusLabel.AutoSize = false; outputStatusLabel.Size = new Size(w - 36, 24);
        mappingGrid = new DataGridView(); mappingGrid.Location = new Point(17, 174); mappingGrid.Size = new Size(w - 34, h - 241); mappingGrid.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        mappingGrid.BackgroundColor = PanelColor; mappingGrid.GridColor = Line; mappingGrid.BorderStyle = BorderStyle.None; mappingGrid.RowHeadersVisible = false; mappingGrid.AllowUserToAddRows = false; mappingGrid.AllowUserToDeleteRows = false; mappingGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; mappingGrid.ColumnHeadersHeight = 38; mappingGrid.RowTemplate.Height = 37; mappingGrid.EnableHeadersVisualStyles = false;
        mappingGrid.ColumnHeadersDefaultCellStyle.BackColor = Panel2; mappingGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White; mappingGrid.DefaultCellStyle.BackColor = PanelColor; mappingGrid.DefaultCellStyle.ForeColor = Color.White; mappingGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(43, 54, 83); mappingGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        DataGridViewComboBoxColumn input = new DataGridViewComboBoxColumn(); input.HeaderText = "GİRİŞ TUŞU / DÜĞMESİ"; input.FillWeight = 50; input.FlatStyle = FlatStyle.Flat; input.DefaultCellStyle.BackColor = Panel2; input.DefaultCellStyle.ForeColor = Color.White; mappingGrid.Columns.Add(input);
        DataGridViewComboBoxColumn output = new DataGridViewComboBoxColumn(); output.HeaderText = "ÇIKIŞ TUŞU / DÜĞMESİ"; output.FillWeight = 50; output.FlatStyle = FlatStyle.Flat; output.DefaultCellStyle.BackColor = Panel2; output.DefaultCellStyle.ForeColor = Color.White; mappingGrid.Columns.Add(output);
        visibleMappingBindings = CurrentRouteBindings();
        foreach (KeyboardBinding bind in visibleMappingBindings)
        {
            int row = mappingGrid.Rows.Add(null, null);
            SetMappingRowChoices(row, bind.Key, bind.Action);
        }
        mappingGrid.EditingControlShowing += delegate(object sender, DataGridViewEditingControlShowingEventArgs e) { ComboBox cb = e.Control as ComboBox; if (cb != null) { cb.KeyDown -= CaptureKeyboardBinding; if (mappingGrid.CurrentCell != null && mappingGrid.CurrentCell.ColumnIndex == 0 && IsKeyboardMouseInputType(Active.MappingInputType)) cb.KeyDown += CaptureKeyboardBinding; } };
        mappingGrid.CellValueChanged += delegate(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= visibleMappingBindings.Count) return;
            KeyboardBinding binding = visibleMappingBindings[e.RowIndex]; string val = Convert.ToString(mappingGrid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value);
            if (e.ColumnIndex == 0) binding.Key = val; else if (e.ColumnIndex == 1) binding.Action = val;
            SaveStore();
        };
        mappingGrid.CurrentCellDirtyStateChanged += delegate { if (mappingGrid.IsCurrentCellDirty) mappingGrid.CommitEdit(DataGridViewDataErrorContexts.Commit); };
        mappingGrid.DataError += delegate(object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
        card.Controls.Add(mappingGrid);
        Button add = ActionButton("+ Eşleme ekle", 17, h - 52, 148, card, true); add.Anchor = AnchorStyles.Bottom | AnchorStyles.Left; add.Click += delegate { KeyboardBinding binding = new KeyboardBinding(Active.MappingInputType, IsKeyboardMouseInputType(Active.MappingInputType) ? "W" : ControlNames(Active.MappingInputType)[0], Active.MappingOutputType, Active.MappingOutputType == "Klavye" ? "Space" : ControlNames(Active.MappingOutputType)[0]); Active.KeyboardBindings.Add(binding); Active.ConfiguredMappingRoutes.Add(RouteKey(Active.MappingInputType, Active.MappingOutputType)); SaveStore(); ShowPage("Tuş atamaları"); };
        Button remove = ActionButton("Seçileni sil", 178, h - 52, 132, card, false); remove.Anchor = AnchorStyles.Bottom | AnchorStyles.Left; remove.Click += delegate { int r = mappingGrid.CurrentCell == null ? -1 : mappingGrid.CurrentCell.RowIndex; if (r < 0 || r >= visibleMappingBindings.Count) return; Active.KeyboardBindings.Remove(visibleMappingBindings[r]); SaveStore(); ShowPage("Tuş atamaları"); };
        Button reset = ActionButton("Standartlara dön", 326, h - 52, 154, card, false); reset.Anchor = AnchorStyles.Bottom | AnchorStyles.Left; reset.Click += delegate { if (outputRunning) StopPadOutput(); Active.KeyboardBindings.RemoveAll(b => b.InputType == Active.MappingInputType && b.OutputType == Active.MappingOutputType); Active.KeyboardBindings.AddRange(DefaultKeyboardBindings(Active.MappingInputType, Active.MappingOutputType)); if (!Active.ConfiguredMappingRoutes.Contains(RouteKey(Active.MappingInputType, Active.MappingOutputType))) Active.ConfiguredMappingRoutes.Add(RouteKey(Active.MappingInputType, Active.MappingOutputType)); SaveStore(); ShowPage("Tuş atamaları"); statusLabel.Text = "Standart eşlemeler yüklendi; satırlardan özelleştirebilirsin."; };
        outputButton = ActionButton(outputRunning ? "Eşlemeyi durdur" : "Eşlemeyi başlat", w - 154, h - 52, 137, card, true); outputButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right; outputButton.Click += delegate { if (outputRunning) StopPadOutput(); else StartPadOutput(); };
        outputButton.BackColor = outputRunning ? Color.FromArgb(193, 91, 91) : Accent;
    }
    ComboBox RouteCombo(string[] values, int x, int y, int width, Control parent)
    {
        ComboBox box = new ComboBox(); box.DropDownStyle = ComboBoxStyle.DropDownList; box.Items.AddRange(values); box.Location = new Point(x, y); box.Size = new Size(width, 32); box.BackColor = Panel2; box.ForeColor = Color.White; box.FlatStyle = FlatStyle.Flat; box.DrawMode = DrawMode.OwnerDrawFixed; box.ItemHeight = 25; box.DrawItem += DrawComboItem; parent.Controls.Add(box); return box;
    }
    void ChangeMappingRoute()
    {
        if (rebuildingMappingRoute || mappingInputTypeBox == null || mappingOutputTypeBox == null || mappingInputTypeBox.SelectedItem == null || mappingOutputTypeBox.SelectedItem == null) return;
        if (outputRunning) StopPadOutput();
        Active.MappingInputType = mappingInputTypeBox.SelectedItem.ToString(); Active.MappingOutputType = mappingOutputTypeBox.SelectedItem.ToString();
        EnsureMappingRoute(Active, Active.MappingInputType, Active.MappingOutputType);
        if (Active.MappingOutputType == "PlayStation") Active.OutputMode = Modes[2]; else if (Active.MappingOutputType == "Xbox") Active.OutputMode = Modes[1];
        SaveStore(); ShowPage("Tuş atamaları");
    }
    void SetMappingRowChoices(int rowIndex, string preferredInput = null, string preferredOutput = null)
    {
        if (mappingGrid == null || rowIndex < 0 || rowIndex >= mappingGrid.Rows.Count) return;
        DataGridViewRow row = mappingGrid.Rows[rowIndex];
        List<string> inputChoices = Active.MappingInputType == "Klavye" ? KeyboardKeys.Where(k => k != "None").ToList() : Active.MappingInputType == "Klavye + Fare" ? KeyboardKeys.Where(k => k != "None").Concat(MouseInputs).ToList() : ControlNames(Active.MappingInputType).ToList();
        DataGridViewComboBoxCell inputCell = (DataGridViewComboBoxCell)row.Cells[0];
        string currentInput = preferredInput ?? Convert.ToString(inputCell.Value);
        inputCell.Items.Clear(); inputCell.Items.AddRange(inputChoices.ToArray());
        if (!inputCell.Items.Contains(currentInput)) currentInput = inputChoices.Count == 0 ? "" : inputChoices[0];
        inputCell.Value = currentInput;

        List<string> outputChoices = Active.MappingOutputType == "Klavye" ? KeyboardKeys.Where(k => k != "None").ToList() : ControlNames(Active.MappingOutputType).Concat(new string[] { "Devre dışı" }).ToList();
        DataGridViewComboBoxCell outputCell = (DataGridViewComboBoxCell)row.Cells[1];
        string currentOutput = preferredOutput ?? Convert.ToString(outputCell.Value);
        outputCell.Items.Clear(); outputCell.Items.AddRange(outputChoices.ToArray());
        if (!outputCell.Items.Contains(currentOutput)) currentOutput = outputChoices.Count == 0 ? "" : outputChoices[0];
        outputCell.Value = currentOutput;
    }
    void CaptureKeyboardBinding(object sender, KeyEventArgs e)
    {
        if (mappingGrid.CurrentCell == null || mappingGrid.CurrentCell.ColumnIndex != 0) return;
        if (e.KeyCode == Keys.Escape) return;
        string key = NormalizeKey(e.KeyCode);
        mappingGrid.CurrentCell.Value = key; mappingGrid.EndEdit(); e.Handled = true; e.SuppressKeyPress = true;
    }

    string NormalizeKey(Keys key)
    {
        int code = (int)key;
        if (code == 16 || code == 160) return "LeftShift";
        if (code == 161) return "RightShift";
        if (code == 17 || code == 162) return "LeftCtrl";
        if (code == 163) return "RightCtrl";
        if (code == 18 || code == 164) return "LeftAlt";
        if (code == 165) return "RightAlt";
        if (code >= 48 && code <= 57) return ((char)code).ToString();
        string name = key.ToString();
        if (name.Length == 2 && name[0] == 'D' && Char.IsDigit(name[1])) return name.Substring(1);
        return name;
    }

    string OutputStatusText()
    {
        if (outputRunning && !outputControllerExpected) return "Eşlemeler etkin · seçili profil sanal kontrolcü çıkışı kullanmıyor.";
        if (outputRunning && outputDeviceConnected) return "Sanal kontrolcü Windows'ta algılandı · eşlenen girdiler oyuna aktarılıyor.";
        if (outputRunning && outputConnectionWarningShown) return "Sanal kontrolcü Windows'ta görünmüyor · VIIPER / USBIP bağlantısını ve sürücüyü kontrol et.";
        if (outputRunning) return "Klavye / fare girdisi yakalanıyor · sanal kontrolcünün Windows'a bağlanması bekleniyor.";
        if (File.Exists(viiperPath)) return "Sanal gamepad altyapısı bulundu · başlamaya hazır.";
        return "Kurulum bileşeni bu uygulamanın içinde · Tek EXE ile kurulum için düğmeye bas.";
    }

    void UpdateOutputUi()
    {
        if (outputStatusLabel != null && !outputStatusLabel.IsDisposed)
        {
            outputStatusLabel.Text = OutputStatusText();
            outputStatusLabel.ForeColor = outputRunning && outputControllerExpected && !outputDeviceConnected ? Color.FromArgb(236, 192, 112) : outputRunning ? Color.FromArgb(112, 220, 165) : Color.FromArgb(236, 192, 112);
        }
        if (outputButton != null && !outputButton.IsDisposed)
        {
            outputButton.Text = outputRunning ? "Eşlemeyi durdur" : "Eşlemeyi başlat";
            outputButton.BackColor = outputRunning ? Color.FromArgb(193, 91, 91) : Accent;
        }
    }

    string SelectedDeviceType()
    {
        string mode = Active.OutputMode ?? "";
        if (mode.IndexOf("DualShock 4", StringComparison.OrdinalIgnoreCase) >= 0) return "dualshock4";
        if (mode.IndexOf("DualSense", StringComparison.OrdinalIgnoreCase) >= 0) return "dualsense";
        if (mode.IndexOf("Fiziksel", StringComparison.OrdinalIgnoreCase) >= 0) return "";
        return "xbox360";
    }

    void StartPadOutput()
    {
        List<KeyboardBinding> routeBindings = CurrentRouteBindings();
        bool needsVirtualController = Active.MappingOutputType != "Klavye" && routeBindings.Count > 0;
        if (Active.MappingOutputType == "PlayStation") Active.OutputMode = Modes[2];
        else if (Active.MappingOutputType == "Xbox") Active.OutputMode = Modes[1];
        if (needsVirtualController && SelectedDeviceType() == "") { MessageBox.Show(this, "Sanal kol çıkışı için PlayStation veya Xbox seç.", "Pulse", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (needsVirtualController && !File.Exists(viiperPath))
        {
            StartBundledViiperInstaller();
            return;
        }
        try
        {
            sourceXInputIndexes.Clear();
            for (uint i = 0; i < 4; i++) { try { XInputState initial; if (XInputGetState(i, out initial) == 0) sourceXInputIndexes.Add(i); } catch { break; } }
            initialRawControllerPaths = SnapshotRawGamepadPaths();
            outputControllerExpected = needsVirtualController;
            outputDeviceConnected = false; outputConnectionWarningShown = false;
            outputStartedAt = DateTime.Now; nextOutputProbeAt = DateTime.MinValue;
            if (needsVirtualController)
            {
                EnsureViiperServer();
                outputDeviceType = SelectedDeviceType();
                string busResponse = ViiperRequest("bus/create");
                Match bus = Regex.Match(busResponse, "\\\"busId\\\"\\s*:\\s*(\\d+)");
                if (!bus.Success) throw new InvalidOperationException("Sanal bus açılamadı: " + busResponse);
                outputBusId = bus.Groups[1].Value;
                string addResponse = ViiperRequest("bus/" + outputBusId + "/add {\"type\":\"" + outputDeviceType + "\"}");
                Match device = Regex.Match(addResponse, "\\\"devId\\\"\\s*:\\s*\\\"?([A-Za-z0-9_-]+)");
                if (!device.Success) throw new InvalidOperationException("Sanal kol oluşturulamadı: " + addResponse);
                outputDeviceId = device.Groups[1].Value;
                outputClient = new TcpClient(); outputClient.NoDelay = true; outputClient.Connect("127.0.0.1", 3242); outputStream = outputClient.GetStream();
                byte[] hello = Encoding.UTF8.GetBytes("bus/" + outputBusId + "/" + outputDeviceId + "\0"); outputStream.Write(hello, 0, hello.Length);
            }
            pressedKeys.Clear(); pressedControllerInputs.Clear(); sentKeyboardOutputs.Clear(); mousePulseExpirations.Clear(); hasLastMousePoint = false;
            keyboardHookProc = KeyboardHookCallback; keyboardHook = SetWindowsHookEx(13, keyboardHookProc, GetModuleHandle(null), 0);
            if (keyboardHook == IntPtr.Zero) throw new InvalidOperationException("Klavye yakalama başlatılamadı. Windows hata kodu: " + Marshal.GetLastWin32Error());
            if (Active.MappingInputType == "Klavye + Fare")
            {
                mouseHookProc = MouseHookCallback; mouseHook = SetWindowsHookEx(14, mouseHookProc, GetModuleHandle(null), 0);
                if (mouseHook == IntPtr.Zero) throw new InvalidOperationException("Fare yakalama başlatılamadı. Windows hata kodu: " + Marshal.GetLastWin32Error());
            }
            outputRunning = true;
            outputTimer = new System.Windows.Forms.Timer(); outputTimer.Interval = 16; outputTimer.Tick += delegate { SendCurrentReport(); }; outputTimer.Start();
            SendCurrentReport(); UpdateOutputUi(); if (statusLabel != null) statusLabel.Text = "Giriş-çıkış eşlemeleri etkin.";
        }
        catch (Exception ex)
        {
            StopPadOutput(); UpdateOutputUi();
            MessageBox.Show(this, "Sanal kol başlatılamadı. VIIPER sürücüsü kurulu ve Windows tarafından yüklenmiş olmalı.\n\n" + ex.Message, "Pulse", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void RunFirstLaunchSetup()
    {
        if (File.Exists(firstRunMarkerPath)) { CompleteFirstRunSetup(); return; }
        if (File.Exists(viiperPath))
        {
            if (!CompleteFirstRunSetup())
                MessageBox.Show(this, "Kurulum zaten mevcut; masaüstü kısayolu oluşturulamadı. " + (firstRunStatus == null ? "" : firstRunStatus.Text), "Pulse Controller Studio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        firstRunDialog = new Form(); firstRunDialog.Text = "Pulse Controller Studio · İlk kurulum"; firstRunDialog.FormBorderStyle = FormBorderStyle.FixedDialog;
        firstRunDialog.StartPosition = FormStartPosition.CenterParent; firstRunDialog.ClientSize = new Size(520, 280); firstRunDialog.BackColor = PanelColor;
        firstRunDialog.ForeColor = Color.White; firstRunDialog.MaximizeBox = false; firstRunDialog.MinimizeBox = false; firstRunDialog.ShowInTaskbar = false;
        Label title = TextLabel("İLK KURULUM", 24, 20, firstRunDialog, false); title.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
        Label details = TextLabel("Sanal kontrolcü için gereken VIIPER bileşeni bu EXE'nin içindedir. Kurulum sihirbazı bileşeni açıp Windows sürücüsünü tamamlatacak; yönetici onayı gerekebilir. Kurulumdan sonra masaüstü kısayolu oluşturulur. Bu adım bir kez yapılır.", 24, 58, firstRunDialog, true);
        details.AutoSize = false; details.Size = new Size(472, 100);
        firstRunStatus = TextLabel("Kurulum başlamadı.", 24, 168, firstRunDialog, true); firstRunStatus.AutoSize = false; firstRunStatus.Size = new Size(472, 35);
        Button install = ActionButton("Kurulumu başlat", 24, 220, 150, firstRunDialog, true); install.Click += delegate { StartBundledViiperInstaller(); };
        firstRunDoneButton = ActionButton("Daha sonra", 350, 220, 145, firstRunDialog, false); firstRunDoneButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        firstRunDoneButton.Click += delegate { firstRunDialog.Close(); };
        firstRunDialog.FormClosed += delegate { firstRunDialog = null; firstRunStatus = null; firstRunDoneButton = null; };
        firstRunDialog.ShowDialog(this);
    }

    string InstallApplicationCopy()
    {
        string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "PulseControllerStudio");
        string target = Path.Combine(directory, "PulseControllerStudio.exe");
        string current = Path.GetFullPath(Application.ExecutablePath);
        if (!String.Equals(current, Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
        {
            Directory.CreateDirectory(directory);
            File.Copy(current, target, true);
        }
        return target;
    }

    bool CompleteFirstRunSetup()
    {
        try
        {
            string applicationPath = InstallApplicationCopy();
            string shortcutPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Pulse Controller Studio.lnk");
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) throw new InvalidOperationException("Windows kısayol oluşturucusu bulunamadı.");
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
            Type shortcutType = shortcut.GetType();
            shortcutType.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { applicationPath });
            shortcutType.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { Path.GetDirectoryName(applicationPath) });
            shortcutType.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { applicationPath + ",0" });
            shortcutType.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { "Pulse Controller Studio" });
            shortcutType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, shortcut, null);
            if (Marshal.IsComObject(shortcut)) Marshal.FinalReleaseComObject(shortcut);
            if (Marshal.IsComObject(shell)) Marshal.FinalReleaseComObject(shell);
            Directory.CreateDirectory(Path.GetDirectoryName(firstRunMarkerPath));
            File.WriteAllText(firstRunMarkerPath, "1" + Environment.NewLine, Encoding.UTF8);
            return true;
        }
        catch (Exception ex)
        {
            if (firstRunStatus != null && !firstRunStatus.IsDisposed) firstRunStatus.Text = "Masaüstü kısayolu oluşturulamadı: " + ex.Message;
            return false;
        }
    }

    const string BundledViiperSha256 = "142c144f6abee8b8a5f6a1abbc7018683444de71d2e45102cde6aaab9b2223e6";

    static bool IsBundledViiperInstallerValid(string path)
    {
        try
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream file = File.OpenRead(path))
            {
                string actual = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
                return String.Equals(actual, BundledViiperSha256, StringComparison.OrdinalIgnoreCase);
            }
        }
        catch { return false; }
    }

    void StartBundledViiperInstaller()
    {
        try
        {
            if (viiperInstallerProcess != null && !viiperInstallerProcess.HasExited)
            {
                if (statusLabel != null) statusLabel.Text = "VIIPER kurulum penceresi zaten açık. Kurulumu orada tamamla.";
                return;
            }
            string directory = Path.Combine(Path.GetTempPath(), "PulseControllerStudio");
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            string installerPath = Path.Combine(directory, "viiper-windows-amd64-" + BundledViiperSha256.Substring(0, 16) + ".exe");
            if (!IsBundledViiperInstallerValid(installerPath))
            {
                Stream resource = typeof(PulseForm).Assembly.GetManifestResourceStream("ViiperInstaller");
                if (resource == null) throw new InvalidOperationException("Bu EXE'de gömülü VIIPER kurulum bileşeni bulunamadı. Uygulamayı Build-Windows.ps1 ile yeniden derle.");
                string temporaryInstallerPath = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    using (resource)
                    using (FileStream file = new FileStream(temporaryInstallerPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)) resource.CopyTo(file);
                    if (!IsBundledViiperInstallerValid(temporaryInstallerPath)) throw new InvalidDataException("Gömülü VIIPER kurulum dosyasının doğrulaması başarısız oldu.");
                    if (File.Exists(installerPath)) File.Delete(installerPath);
                    File.Move(temporaryInstallerPath, installerPath);
                }
                finally { try { if (File.Exists(temporaryInstallerPath)) File.Delete(temporaryInstallerPath); } catch { } }
            }
            ProcessStartInfo start = new ProcessStartInfo(installerPath, "");
            start.UseShellExecute = true; start.Verb = "runas"; start.WorkingDirectory = Path.GetDirectoryName(installerPath);
            viiperInstallerProcess = Process.Start(start);
            if (viiperInstallerProcess == null) throw new InvalidOperationException("Kurulum programı başlatılamadı.");
            viiperInstallerProcess.EnableRaisingEvents = true;
            viiperInstallerProcess.Exited += delegate
            {
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (IsDisposed) return;
                        if (File.Exists(viiperPath))
                        {
                            UpdateOutputUi();
                            bool completed = CompleteFirstRunSetup();
                            string completedText = completed
                                ? "Kurulum tamamlandı. Masaüstü kısayolu hazır; bir sonraki açılışta bu kurulum tekrarlanmayacak. Sürücü için Windows'u yeniden başlatman gerekebilir."
                                : "VIIPER kuruldu ancak masaüstü kısayolu oluşturulamadı. " + (firstRunStatus == null ? "" : firstRunStatus.Text);
                            if (statusLabel != null) statusLabel.Text = completedText;
                            if (firstRunStatus != null && !firstRunStatus.IsDisposed) firstRunStatus.Text = completedText;
                            if (firstRunDoneButton != null && !firstRunDoneButton.IsDisposed)
                            {
                                firstRunDoneButton.Text = completed ? "Uygulamaya geç" : "Daha sonra";
                                if (completed) firstRunDoneButton.Click += delegate { if (firstRunDialog != null) firstRunDialog.Close(); };
                            }
                        }
                        else
                        {
                            if (statusLabel != null) statusLabel.Text = "VIIPER kurulumu tamamlanmadı. Kurulum penceresini kontrol edip yeniden dene.";
                            if (firstRunStatus != null && !firstRunStatus.IsDisposed) firstRunStatus.Text = "Kurulum tamamlanmadı; kurulumu yeniden deneyebilirsin.";
                        }
                    });
                }
                catch { }
            };
            if (statusLabel != null) statusLabel.Text = "VIIPER kurulum penceresi açıldı. Lisansı inceleyip USBIP sürücü adımını tamamla; Windows yönetici izni sorabilir.";
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            if (ex.NativeErrorCode == 1223)
            {
                if (statusLabel != null) statusLabel.Text = "Windows yönetici izni verilmedi; sanal gamepad kurulumu yapılmadı.";
                return;
            }
            MessageBox.Show(this, "VIIPER kurulumu başlatılamadı. " + ex.Message, "Sanal gamepad kurulumu", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Gömülü VIIPER kurulumu açılamadı. " + ex.Message, "Sanal gamepad kurulumu", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void EnsureViiperServer()
    {
        for (int i = 0; i < 20; i++)
        {
            try { ViiperRequest("ping"); return; } catch { }
            if (i == 0)
            {
                ProcessStartInfo start = new ProcessStartInfo(viiperPath, "server --api.auto-attach-local-client=true"); start.UseShellExecute = false; start.CreateNoWindow = true; start.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(start);
            }
            Thread.Sleep(150);
        }
        throw new InvalidOperationException("VIIPER sunucusuna bağlanılamadı. Sürücü kurulumunu tamamlayıp Windows'u yeniden başlatmayı dene.");
    }

    string ViiperRequest(string command)
    {
        using (TcpClient client = new TcpClient())
        {
            client.ReceiveTimeout = 3000; client.SendTimeout = 3000; client.Connect("127.0.0.1", 3242);
            using (NetworkStream stream = client.GetStream())
            {
                byte[] request = Encoding.UTF8.GetBytes(command + "\0"); stream.Write(request, 0, request.Length);
                using (MemoryStream response = new MemoryStream())
                {
                    byte[] data = new byte[2048]; int read;
                    while ((read = stream.Read(data, 0, data.Length)) > 0) response.Write(data, 0, read);
                    return Encoding.UTF8.GetString(response.ToArray()).Trim();
                }
            }
        }
    }

    bool IsMappedKey(string key)
    {
        if (!IsKeyboardMouseInputType(Active.MappingInputType)) return false;
        foreach (KeyboardBinding binding in CurrentRouteBindings()) if (binding.InputType == Active.MappingInputType && String.Equals(binding.Key, key, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    bool IsCapturingMappingKey()
    {
        return mappingGrid != null && !mappingGrid.IsDisposed && mappingGrid.ContainsFocus && mappingGrid.IsCurrentCellInEditMode && mappingGrid.CurrentCell != null && mappingGrid.CurrentCell.ColumnIndex == 0;
    }

    IntPtr KeyboardHookCallback(int code, IntPtr message, IntPtr data)
    {
        if (code >= 0 && outputRunning && !IsCapturingMappingKey())
        {
            int msg = message.ToInt32(); bool down = msg == 0x0100 || msg == 0x0104; bool up = msg == 0x0101 || msg == 0x0105;
            if (down || up)
            {
                LowLevelKeyboardData keyData = (LowLevelKeyboardData)Marshal.PtrToStructure(data, typeof(LowLevelKeyboardData));
                if ((keyData.Flags & 0x10) != 0) return CallNextHookEx(keyboardHook, code, message, data);
                string key = NormalizeKey((Keys)keyData.VirtualKey);
            if (IsMappedKey(key))
            {
                if (down)
                {
                    bool newlyPressed = pressedKeys.Add(key);
                    if (newlyPressed && statusLabel != null)
                    {
                        KeyboardBinding route = CurrentRouteBindings().FirstOrDefault(item => item.InputType == Active.MappingInputType && String.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase));
                        if (route != null) statusLabel.Text = "Klavye girdisi alındı: " + key + " → " + route.OutputType + " / " + route.Action;
                    }
                }
                else pressedKeys.Remove(key);
                // The low-level hook must not eat a game key until Windows can see its virtual pad.
                if (Active.MappingOutputType == "Klavye" || outputDeviceConnected) return (IntPtr)1;
            }
            }
        }
        return CallNextHookEx(keyboardHook, code, message, data);
    }

    bool IsOwnProcessForeground()
    {
        uint processId; GetWindowThreadProcessId(GetForegroundWindow(), out processId);
        return processId == (uint)Environment.ProcessId;
    }

    string MouseButtonSource(int message, uint mouseData)
    {
        switch (message)
        {
            case 0x0201: case 0x0202: return "Fare sol tık";
            case 0x0204: case 0x0205: return "Fare sağ tık";
            case 0x0207: case 0x0208: return "Fare orta tık";
            case 0x020B: case 0x020C: return ((mouseData >> 16) & 0xFFFF) == 1 ? "Fare yan tuş 1" : "Fare yan tuş 2";
            default: return null;
        }
    }

    bool PulseMouseSource(string source, int amount)
    {
        if (!IsMappedKey(source)) return false;
        string opposite = null;
        switch (source)
        {
            case "Fare hareketi sol": opposite = "Fare hareketi sağ"; break; case "Fare hareketi sağ": opposite = "Fare hareketi sol"; break;
            case "Fare hareketi yukarı": opposite = "Fare hareketi aşağı"; break; case "Fare hareketi aşağı": opposite = "Fare hareketi yukarı"; break;
            case "Fare tekerlek yukarı": opposite = "Fare tekerlek aşağı"; break; case "Fare tekerlek aşağı": opposite = "Fare tekerlek yukarı"; break;
        }
        if (opposite != null) { mousePulseExpirations.Remove(opposite); pressedKeys.Remove(opposite); }
        bool newlyPressed = pressedKeys.Add(source);
        int duration = Math.Max(24, Math.Min(120, 24 + Math.Abs(amount) * 2));
        mousePulseExpirations[source] = DateTime.Now.AddMilliseconds(duration);
        if (newlyPressed && statusLabel != null)
        {
            KeyboardBinding route = CurrentRouteBindings().FirstOrDefault(item => item.InputType == Active.MappingInputType && String.Equals(item.Key, source, StringComparison.OrdinalIgnoreCase));
            if (route != null) statusLabel.Text = "Fare girdisi alındı: " + source + " → " + route.OutputType + " / " + route.Action;
        }
        return true;
    }

    IntPtr MouseHookCallback(int code, IntPtr message, IntPtr data)
    {
        if (code >= 0 && outputRunning && Active.MappingInputType == "Klavye + Fare" && !IsCapturingMappingKey())
        {
            int msg = message.ToInt32(); LowLevelMouseData mouse = (LowLevelMouseData)Marshal.PtrToStructure(data, typeof(LowLevelMouseData));
            if ((mouse.Flags & 0x01) == 0)
            {
                bool mapped = false;
                if (msg == 0x0200)
                {
                    if (!hasLastMousePoint) { lastMousePoint = mouse.Point; hasLastMousePoint = true; }
                    else
                    {
                        int dx = mouse.Point.X - lastMousePoint.X, dy = mouse.Point.Y - lastMousePoint.Y; lastMousePoint = mouse.Point;
                        if (Math.Abs(dx) > 0) mapped |= PulseMouseSource(dx < 0 ? "Fare hareketi sol" : "Fare hareketi sağ", dx);
                        if (Math.Abs(dy) > 0) mapped |= PulseMouseSource(dy < 0 ? "Fare hareketi yukarı" : "Fare hareketi aşağı", dy);
                    }
                }
                else if (msg == 0x020A)
                {
                    short delta = unchecked((short)((mouse.MouseData >> 16) & 0xFFFF));
                    if (delta != 0) mapped = PulseMouseSource(delta > 0 ? "Fare tekerlek yukarı" : "Fare tekerlek aşağı", delta / 120);
                }
                else
                {
                    string source = MouseButtonSource(msg, mouse.MouseData);
                    if (source != null && IsMappedKey(source))
                    {
                        bool down = msg == 0x0201 || msg == 0x0204 || msg == 0x0207 || msg == 0x020B;
                        if (down)
                        {
                            bool newlyPressed = pressedKeys.Add(source);
                            if (newlyPressed && statusLabel != null)
                            {
                                KeyboardBinding route = CurrentRouteBindings().FirstOrDefault(item => item.InputType == Active.MappingInputType && String.Equals(item.Key, source, StringComparison.OrdinalIgnoreCase));
                                if (route != null) statusLabel.Text = "Fare girdisi alındı: " + source + " → " + route.OutputType + " / " + route.Action;
                            }
                        }
                        else pressedKeys.Remove(source);
                        mapped = true;
                    }
                }
                if (mapped && (Active.MappingOutputType == "Klavye" || outputDeviceConnected) && !IsOwnProcessForeground()) return (IntPtr)1;
            }
        }
        return CallNextHookEx(mouseHook, code, message, data);
    }

    bool HasAction(HashSet<string> actions, string action) { return actions.Contains(action); }
    int Axis(HashSet<string> actions, string positive, string negative) { return (HasAction(actions, positive) ? 1 : 0) - (HasAction(actions, negative) ? 1 : 0); }
    void PutU16(byte[] report, int offset, ushort value) { report[offset] = (byte)(value & 255); report[offset + 1] = (byte)(value >> 8); }
    void PutU32(byte[] report, int offset, uint value) { report[offset] = (byte)value; report[offset + 1] = (byte)(value >> 8); report[offset + 2] = (byte)(value >> 16); report[offset + 3] = (byte)(value >> 24); }
    void PutI16(byte[] report, int offset, short value) { PutU16(report, offset, unchecked((ushort)value)); }

    byte[] MakeDeviceReport(HashSet<string> actions)
    {
        int lx = Axis(actions, "Sol çubuk sağ", "Sol çubuk sol"), ly = Axis(actions, "Sol çubuk yukarı", "Sol çubuk aşağı");
        int rx = Axis(actions, "Sağ çubuk sağ", "Sağ çubuk sol"), ry = Axis(actions, "Sağ çubuk yukarı", "Sağ çubuk aşağı");
        bool leftUp = HasAction(actions, "D-pad yukarı"), leftDown = HasAction(actions, "D-pad aşağı"), dpadLeft = HasAction(actions, "D-pad sol"), dpadRight = HasAction(actions, "D-pad sağ");
        bool a = HasAction(actions, "A"), b = HasAction(actions, "B"), x = HasAction(actions, "X"), y = HasAction(actions, "Y");
        bool lb = HasAction(actions, "LB"), rb = HasAction(actions, "RB"), lt = HasAction(actions, "LT"), rt = HasAction(actions, "RT");
        bool view = HasAction(actions, "Görünüm"), menu = HasAction(actions, "Menü"), l3 = HasAction(actions, "Sol çubuk basışı"), r3 = HasAction(actions, "Sağ çubuk basışı");
        byte dpad = (byte)((leftUp ? 1 : 0) | (leftDown ? 2 : 0) | (dpadLeft ? 4 : 0) | (dpadRight ? 8 : 0));
        if (outputDeviceType == "xbox360")
        {
            uint buttons = 0; if (leftUp) buttons |= 0x0001; if (leftDown) buttons |= 0x0002; if (dpadLeft) buttons |= 0x0004; if (dpadRight) buttons |= 0x0008;
            if (menu) buttons |= 0x0010; if (view) buttons |= 0x0020; if (l3) buttons |= 0x0040; if (r3) buttons |= 0x0080;
            if (lb) buttons |= 0x0100; if (rb) buttons |= 0x0200; if (a) buttons |= 0x1000; if (b) buttons |= 0x2000; if (x) buttons |= 0x4000; if (y) buttons |= 0x8000;
            byte[] report = new byte[20]; PutU32(report, 0, buttons); report[4] = lt ? (byte)255 : (byte)0; report[5] = rt ? (byte)255 : (byte)0;
            PutI16(report, 6, (short)(lx * 32767)); PutI16(report, 8, (short)(ly * 32767)); PutI16(report, 10, (short)(rx * 32767)); PutI16(report, 12, (short)(ry * 32767)); return report;
        }
        uint psButtons = 0;
        if (x) psButtons |= 0x10; if (a) psButtons |= 0x20; if (b) psButtons |= 0x40; if (y) psButtons |= 0x80;
        if (lb) psButtons |= 0x100; if (rb) psButtons |= 0x200; if (lt) psButtons |= 0x400; if (rt) psButtons |= 0x800;
        if (view) psButtons |= 0x1000; if (menu) psButtons |= 0x2000; if (l3) psButtons |= 0x4000; if (r3) psButtons |= 0x8000;
        if (outputDeviceType == "dualshock4")
        {
            byte[] report = new byte[31]; report[0] = unchecked((byte)(sbyte)(lx * 127)); report[1] = unchecked((byte)(sbyte)(-ly * 127));
            report[2] = unchecked((byte)(sbyte)(rx * 127)); report[3] = unchecked((byte)(sbyte)(-ry * 127));
            PutU16(report, 4, (ushort)psButtons); report[6] = dpad; report[7] = lt ? (byte)255 : (byte)0; report[8] = rt ? (byte)255 : (byte)0; return report;
        }
        byte[] dualSense = new byte[33]; dualSense[0] = unchecked((byte)(sbyte)(lx * 127)); dualSense[1] = unchecked((byte)(sbyte)(-ly * 127));
        dualSense[2] = unchecked((byte)(sbyte)(rx * 127)); dualSense[3] = unchecked((byte)(sbyte)(-ry * 127));
        PutU32(dualSense, 4, psButtons); dualSense[8] = dpad; dualSense[9] = lt ? (byte)255 : (byte)0; dualSense[10] = rt ? (byte)255 : (byte)0; return dualSense;
    }

    bool XInputButton(XInputGamepad pad, ushort mask) { return (pad.Buttons & mask) != 0; }
    void AddControllerInput(HashSet<string> inputs, int index, string control, bool down)
    {
        string sourceType = Active.MappingInputType;
        if (down && (sourceType == "PlayStation" || sourceType == "Xbox")) inputs.Add(sourceType + ":" + control);
    }
    HashSet<string> ReadControllerInputs()
    {
        HashSet<string> inputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (uint i in sourceXInputIndexes)
        {
            if (Active.MappingInputType != "Xbox") break;
            XInputState state;
            try { if (XInputGetState(i, out state) != 0) continue; } catch { break; }
            int number = (int)i + 1; XInputGamepad pad = state.Gamepad;
            AddControllerInput(inputs, number, "D-pad yukarı", XInputButton(pad, 0x0001)); AddControllerInput(inputs, number, "D-pad aşağı", XInputButton(pad, 0x0002));
            AddControllerInput(inputs, number, "D-pad sol", XInputButton(pad, 0x0004)); AddControllerInput(inputs, number, "D-pad sağ", XInputButton(pad, 0x0008));
            AddControllerInput(inputs, number, "Menü", XInputButton(pad, 0x0010)); AddControllerInput(inputs, number, "Görünüm", XInputButton(pad, 0x0020));
            AddControllerInput(inputs, number, "Sol çubuk basışı", XInputButton(pad, 0x0040)); AddControllerInput(inputs, number, "Sağ çubuk basışı", XInputButton(pad, 0x0080));
            AddControllerInput(inputs, number, "LB", XInputButton(pad, 0x0100)); AddControllerInput(inputs, number, "RB", XInputButton(pad, 0x0200));
            AddControllerInput(inputs, number, "A", XInputButton(pad, 0x1000)); AddControllerInput(inputs, number, "B", XInputButton(pad, 0x2000));
            AddControllerInput(inputs, number, "X", XInputButton(pad, 0x4000)); AddControllerInput(inputs, number, "Y", XInputButton(pad, 0x8000));
            AddControllerInput(inputs, number, "LT", pad.LeftTrigger > 30); AddControllerInput(inputs, number, "RT", pad.RightTrigger > 30);
            AddControllerInput(inputs, number, "Sol çubuk sol", pad.LX < -12000); AddControllerInput(inputs, number, "Sol çubuk sağ", pad.LX > 12000);
            AddControllerInput(inputs, number, "Sol çubuk yukarı", pad.LY > 12000); AddControllerInput(inputs, number, "Sol çubuk aşağı", pad.LY < -12000);
            AddControllerInput(inputs, number, "Sağ çubuk sol", pad.RX < -12000); AddControllerInput(inputs, number, "Sağ çubuk sağ", pad.RX > 12000);
            AddControllerInput(inputs, number, "Sağ çubuk yukarı", pad.RY > 12000); AddControllerInput(inputs, number, "Sağ çubuk aşağı", pad.RY < -12000);
        }
        if (Active.MappingInputType == "PlayStation") ReadDirectInputPlayStation(inputs);
        return inputs;
    }

    static bool AxisPressed(uint value, uint minimum, uint maximum, bool positive)
    {
        if (maximum <= minimum) return false;
        double midpoint = (maximum + (double)minimum) / 2.0;
        double threshold = (maximum - (double)minimum) * 0.22;
        return positive ? value >= midpoint + threshold : value <= midpoint - threshold;
    }

    void ReadDirectInputPlayStation(HashSet<string> inputs)
    {
        uint count;
        try { count = JoyGetNumDevs(); } catch { return; }
        for (uint index = 0; index < count; index++)
        {
            try
            {
                JoyCaps caps;
                if (JoyGetDevCaps(new UIntPtr(index), out caps, (uint)Marshal.SizeOf(typeof(JoyCaps))) != 0) continue;
                string name = caps.ProductName ?? "";
                bool sony = caps.ManufacturerId == 0x054C || name.IndexOf("Sony", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("PlayStation", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("DualShock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("DualSense", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Wireless Controller", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!sony) continue;
                JoyInfoEx info = new JoyInfoEx(); info.Size = (uint)Marshal.SizeOf(typeof(JoyInfoEx)); info.Flags = 0x000000FF;
                if (JoyGetPosEx(index, ref info) != 0) continue;
                bool[] buttons = new bool[12];
                for (int button = 0; button < buttons.Length; button++) buttons[button] = (info.Buttons & (1U << button)) != 0;
                string[] buttonActions = new string[] { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "Görünüm", "Menü", "Sol çubuk basışı", "Sağ çubuk basışı" };
                for (int button = 0; button < buttons.Length; button++) AddControllerInput(inputs, (int)index, buttonActions[button], buttons[button]);
                AddControllerInput(inputs, (int)index, "Sol çubuk sol", AxisPressed(info.X, caps.XMin, caps.XMax, false));
                AddControllerInput(inputs, (int)index, "Sol çubuk sağ", AxisPressed(info.X, caps.XMin, caps.XMax, true));
                AddControllerInput(inputs, (int)index, "Sol çubuk yukarı", AxisPressed(info.Y, caps.YMin, caps.YMax, false));
                AddControllerInput(inputs, (int)index, "Sol çubuk aşağı", AxisPressed(info.Y, caps.YMin, caps.YMax, true));
                AddControllerInput(inputs, (int)index, "Sağ çubuk sol", AxisPressed(info.R, caps.RMin, caps.RMax, false));
                AddControllerInput(inputs, (int)index, "Sağ çubuk sağ", AxisPressed(info.R, caps.RMin, caps.RMax, true));
                AddControllerInput(inputs, (int)index, "Sağ çubuk yukarı", AxisPressed(info.U, caps.UMin, caps.UMax, false));
                AddControllerInput(inputs, (int)index, "Sağ çubuk aşağı", AxisPressed(info.U, caps.UMin, caps.UMax, true));
                bool povActive = info.Pov != 0xFFFFU && info.Pov <= 35999U;
                if (povActive)
                {
                    int angle = (int)info.Pov;
                    AddControllerInput(inputs, (int)index, "D-pad yukarı", angle >= 31500 || angle <= 4500);
                    AddControllerInput(inputs, (int)index, "D-pad sağ", angle >= 4500 && angle <= 13500);
                    AddControllerInput(inputs, (int)index, "D-pad aşağı", angle >= 13500 && angle <= 22500);
                    AddControllerInput(inputs, (int)index, "D-pad sol", angle >= 22500 && angle <= 31500);
                }
            }
            catch { }
        }
    }

    byte KeyboardVirtualKey(string name)
    {
        if (String.IsNullOrEmpty(name)) return 0;
        if (name.Length == 1) return (byte)Char.ToUpperInvariant(name[0]);
        Keys key;
        switch (name)
        {
            case "LeftShift": key = Keys.LShiftKey; break; case "RightShift": key = Keys.RShiftKey; break;
            case "LeftCtrl": key = Keys.LControlKey; break; case "RightCtrl": key = Keys.RControlKey; break;
            case "LeftAlt": key = Keys.LMenu; break; case "RightAlt": key = Keys.RMenu; break;
            case "Space": key = Keys.Space; break; case "Enter": key = Keys.Enter; break;
            case "Up": key = Keys.Up; break; case "Down": key = Keys.Down; break; case "Left": key = Keys.Left; break; case "Right": key = Keys.Right; break;
            default: if (!Enum.TryParse<Keys>(name, true, out key)) return 0; break;
        }
        return (byte)((int)key & 255);
    }
    void SendKeyboardOutputs(HashSet<string> desired)
    {
        foreach (string key in sentKeyboardOutputs) if (!desired.Contains(key)) { byte vk = KeyboardVirtualKey(key); if (vk != 0) keybd_event(vk, 0, 0x0002, UIntPtr.Zero); }
        foreach (string key in desired) if (!sentKeyboardOutputs.Contains(key)) { byte vk = KeyboardVirtualKey(key); if (vk != 0) keybd_event(vk, 0, 0, UIntPtr.Zero); }
        sentKeyboardOutputs = desired;
    }

    void SendCurrentReport()
    {
        if (!outputRunning) return;
        try
        {
            ProbeVirtualOutputController();
            DateTime now = DateTime.Now;
            foreach (string source in mousePulseExpirations.Where(item => item.Value <= now).Select(item => item.Key).ToList())
            {
                mousePulseExpirations.Remove(source); pressedKeys.Remove(source);
            }
            pressedControllerInputs = ReadControllerInputs();
            HashSet<string> actions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> keyboardOutputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyboardBinding binding in CurrentRouteBindings())
            {
                bool down = IsKeyboardMouseInputType(binding.InputType) ? pressedKeys.Contains(binding.Key) : pressedControllerInputs.Contains(binding.InputType + ":" + CanonicalControl(binding.InputType, binding.Key));
                if (!down) continue;
                if (binding.OutputType != "Klavye" && binding.Action != "Devre dışı") actions.Add(CanonicalControl(binding.OutputType, binding.Action));
                else if (binding.OutputType == "Klavye") keyboardOutputs.Add(binding.Action);
            }
            SendKeyboardOutputs(keyboardOutputs);
            if (outputStream != null) { byte[] report = MakeDeviceReport(actions); outputStream.Write(report, 0, report.Length); }
        }
        catch (Exception ex)
        {
            StopPadOutput(); UpdateOutputUi();
            if (statusLabel != null) statusLabel.Text = "Eşleme durdu: " + ex.Message;
        }
    }

    void StopPadOutput()
    {
        try { if (outputStream != null) { byte[] neutral = MakeDeviceReport(new HashSet<string>()); outputStream.Write(neutral, 0, neutral.Length); } } catch { }
        SendKeyboardOutputs(new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        outputRunning = false; outputDeviceConnected = false; outputConnectionWarningShown = false; outputControllerExpected = false;
        pressedKeys.Clear(); pressedControllerInputs.Clear(); mousePulseExpirations.Clear(); hasLastMousePoint = false;
        if (outputTimer != null) { outputTimer.Stop(); outputTimer.Dispose(); outputTimer = null; }
        if (keyboardHook != IntPtr.Zero) { UnhookWindowsHookEx(keyboardHook); keyboardHook = IntPtr.Zero; }
        if (mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(mouseHook); mouseHook = IntPtr.Zero; }
        if (outputStream != null) { outputStream.Close(); outputStream = null; }
        if (outputClient != null) { outputClient.Close(); outputClient = null; }
        string busId = outputBusId, deviceId = outputDeviceId; outputBusId = null; outputDeviceId = null;
        if (!String.IsNullOrEmpty(busId))
        {
            try { if (!String.IsNullOrEmpty(deviceId)) ViiperRequest("bus/" + busId + "/remove " + deviceId); } catch { }
            try { ViiperRequest("bus/remove " + busId); } catch { }
        }
        UpdateOutputUi();
    }
    void BuildSliders(Panel p, bool triggers)
    {
        int y = 49;
        AddSlider(p, triggers ? "Tetik direnci" : "Çubuk hassasiyeti", triggers ? Active.TriggerResistance : Active.Sensitivity, 0, 100, triggers, y); y += 105;
        if (triggers) { AddSlider(p, "Tetik noktası", 20, 0, 100, false, y); y += 105; }
        else { AddSlider(p, "Ölü bölge", Active.DeadZone, 0, 30, true, y); y += 105; AddSlider(p, "Titreşim gücü", Active.Rumble, 0, 100, false, y); y += 105; }
        Label note = TextLabel("Değerler bu profile kaydedilir. Donanıma aktarım şu sürümde kapalıdır.", 18, y + 5, p, true); note.MaximumSize = new Size(p.Width - 36, 70); note.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
    }
    void AddSlider(Panel p, string title, int value, int min, int max, bool persist, int y)
    {
        Label l = TextLabel(title, 18, y, p, false); l.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        Label val = TextLabel(value + "%", p.Width - 60, y, p, true); val.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        TrackBar t = new TrackBar(); t.Minimum = min; t.Maximum = max; t.Value = Math.Max(min, Math.Min(max, value)); t.TickStyle = TickStyle.None; t.Location = new Point(12, y + 23); t.Size = new Size(p.Width - 28, 39); t.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; p.Controls.Add(t);
        t.ValueChanged += delegate { val.Text = t.Value + "%"; if (!persist) return; if (title == "Çubuk hassasiyeti") Active.Sensitivity = t.Value; if (title == "Ölü bölge") Active.DeadZone = t.Value; if (title == "Titreşim gücü") Active.Rumble = t.Value; if (title == "Tetik direnci") Active.TriggerResistance = t.Value; SaveStore(); };
    }
    void BuildTuning(bool triggers)
    {
        int w = Math.Max(620, pageHost.ClientSize.Width - 48); Panel card = Card(triggers ? "ADAPTİF TETİKLER" : "TİTREŞİM VE SES", 24, 105, w, 440, pageHost);
        if (triggers) { BuildSliders(card, true); Label mode = TextLabel("Sol ve sağ tetik için mod", 18, 270, card, false); ComboBox c = new ComboBox(); StyleCombo(c); c.Items.AddRange(new object[] { "Kapalı", "Direnç", "Hızlı tetik", "Silah", "Yay" }); c.SelectedIndex = 1; c.Location = new Point(18, 295); c.Width = 320; card.Controls.Add(c); }
        else BuildSliders(card, false);
    }
    void BuildLighting()
    {
        int w = Math.Max(620, pageHost.ClientSize.Width - 48); Panel card = Card("IŞIKLANDIRMA", 24, 105, w, 330, pageHost);
        TextLabel("LED rengi", 18, 55, card, false); Button color = ActionButton("Renk seç…", 18, 81, 125, card, false);
        try { color.BackColor = ColorTranslator.FromHtml(Active.LedColor); } catch { }
        color.Click += delegate
        {
            using (ColorDialog dialog = new ColorDialog())
            {
                try { dialog.Color = ColorTranslator.FromHtml(Active.LedColor); } catch { }
                if (dialog.ShowDialog(this) == DialogResult.OK) { Active.LedColor = ColorTranslator.ToHtml(dialog.Color); color.BackColor = dialog.Color; SaveStore(); ApplyControllerLighting(); }
            }
        };
        TextLabel("Işık sahnesi", 18, 139, card, false); ComboBox scene = new ComboBox(); StyleCombo(scene); scene.Items.AddRange(new object[] { "Sabit", "Nefes", "Renk döngüsü", "Kapalı" });
        if (!scene.Items.Contains(Active.LightingScene)) Active.LightingScene = "Sabit";
        scene.SelectedItem = Active.LightingScene; scene.Location = new Point(18, 164); scene.Width = 320; card.Controls.Add(scene);
        scene.SelectedIndexChanged += delegate
        {
            if (scene.SelectedItem == null) return;
            Active.LightingScene = scene.SelectedItem.ToString(); lightingPhase = 0; SaveStore(); ApplyControllerLighting();
        };
        lightingStatusLabel = TextLabel("DualShock 4 ve DualSense ışık çubuğu denetlenir. Xbox kollarında renkli LED denetimi yoktur.", 18, 220, card, true);
        lightingStatusLabel.AutoSize = false; lightingStatusLabel.Size = new Size(w - 36, 54);
        if (lightingTimer != null) { lightingTimer.Stop(); lightingTimer.Dispose(); }
        lightingTimer = new System.Windows.Forms.Timer(); lightingTimer.Interval = 180; lightingTimer.Tick += delegate { lightingPhase = (lightingPhase + 0.04) % 1.0; ApplyControllerLighting(); };
        ApplyControllerLighting();
    }

    static uint Crc32Le(uint crc, byte[] data, int offset, int count)
    {
        for (int i = 0; i < count; i++)
        {
            crc ^= data[offset + i];
            for (int bit = 0; bit < 8; bit++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320U : crc >> 1;
        }
        return crc;
    }

    static void SignSonyBluetoothReport(byte[] report)
    {
        byte[] seed = new byte[] { 0xA2 };
        uint crc = Crc32Le(0xFFFFFFFFU, seed, 0, 1);
        crc = ~Crc32Le(crc, report, 0, report.Length - 4);
        int offset = report.Length - 4;
        report[offset] = (byte)crc; report[offset + 1] = (byte)(crc >> 8);
        report[offset + 2] = (byte)(crc >> 16); report[offset + 3] = (byte)(crc >> 24);
    }

    Color LightingColor()
    {
        Color baseColor;
        try { baseColor = ColorTranslator.FromHtml(Active.LedColor); } catch { baseColor = Color.FromArgb(117, 140, 255); }
        if (Active.LightingScene == "Kapalı") return Color.Black;
        if (Active.LightingScene == "Nefes")
        {
            double scale = 0.12 + 0.88 * (0.5 + 0.5 * Math.Sin(lightingPhase * Math.PI * 2));
            return Color.FromArgb((int)(baseColor.R * scale), (int)(baseColor.G * scale), (int)(baseColor.B * scale));
        }
        if (Active.LightingScene == "Renk döngüsü")
        {
            double hue = lightingPhase * 6.0; int sector = (int)Math.Floor(hue); double fraction = hue - sector;
            double q = 1.0 - fraction;
            switch (sector % 6)
            {
                case 0: return Color.FromArgb(255, (int)(fraction * 255), 0);
                case 1: return Color.FromArgb((int)(q * 255), 255, 0);
                case 2: return Color.FromArgb(0, 255, (int)(fraction * 255));
                case 3: return Color.FromArgb(0, (int)(q * 255), 255);
                case 4: return Color.FromArgb((int)(fraction * 255), 0, 255);
                default: return Color.FromArgb(255, 0, (int)(q * 255));
            }
        }
        return baseColor;
    }

    void ApplyControllerLighting()
    {
        bool animated = Active.LightingScene == "Nefes" || Active.LightingScene == "Renk döngüsü";
        if (lightingTimer != null)
        {
            if (animated && lightingStatusLabel != null && !lightingStatusLabel.IsDisposed) lightingTimer.Start();
            else lightingTimer.Stop();
        }
        if (lightingStatusLabel == null || lightingStatusLabel.IsDisposed) return;
        Color color = LightingColor(); int applied = 0; bool accessError = false; bool matchingDevice = false;
        try
        {
            foreach (HidDevice device in DeviceList.Local.GetHidDevices(0x054C))
            {
                int product = device.ProductID;
                bool ds4 = product == 0x05C4 || product == 0x09CC;
                bool dualSense = product == 0x0CE6 || product == 0x0DF2;
                if (!ds4 && !dualSense) continue;
                matchingDevice = true;
                int length = device.GetMaxOutputReportLength();
                byte[] report = new byte[length];
                if (ds4)
                {
                    if (length == 32) { report[0] = 0x05; report[1] = 0x02; report[6] = color.R; report[7] = color.G; report[8] = color.B; }
                    else if (length == 78) { report[0] = 0x11; report[1] = 0xC0; report[3] = 0x02; report[8] = color.R; report[9] = color.G; report[10] = color.B; SignSonyBluetoothReport(report); }
                    else continue;
                }
                else
                {
                    if (length == 63) { report[0] = 0x02; report[2] = 0x04; report[45] = color.R; report[46] = color.G; report[47] = color.B; }
                    else if (length == 78) { report[0] = 0x31; report[2] = 0x10; report[4] = 0x04; report[47] = color.R; report[48] = color.G; report[49] = color.B; SignSonyBluetoothReport(report); }
                    else continue;
                }
                try { using (HidStream stream = device.Open()) { stream.Write(report, 0, report.Length); applied++; } }
                catch (UnauthorizedAccessException) { accessError = true; }
                catch (IOException) { accessError = true; }
            }
        }
        catch { accessError = true; }
        if (applied > 0) lightingStatusLabel.Text = "LED rengi bağlı PlayStation koluna gönderildi.";
        else if (accessError && matchingDevice) lightingStatusLabel.Text = "Kontrolcü ışığına erişilemedi. Kontrolcüyü kapatıp aç veya başka uygulamaların kolu kullanmadığını doğrula.";
        else if (matchingDevice) lightingStatusLabel.Text = "Bu PlayStation bağlantısı renk raporunu kabul etmedi. Kolu USB ya da Bluetooth ile yeniden bağla.";
        else lightingStatusLabel.Text = "DualShock 4 / DualSense bulunamadı. Xbox kolu bağlandıysa LED rengi donanım tarafından ayarlanamaz.";
    }
    [STAThread]
    public static void Main()
    {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new PulseForm());
    }
}
