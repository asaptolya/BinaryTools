using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Linq;

static class Program {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [STAThread] static int Main(string[] args) {
        try { if (!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDPIAware(); } catch { SetProcessDPIAware(); }
        if (args.Length > 0 && args[0]=="--self-test") {
            try {
                if (BinaryInputPanel.Encode("A")!="01000001 " || BinaryInputPanel.Encode("А")!="11010000 10010000 ") return 7;
                if (Reader.Decode("01000001 11010000 10010000",true)!="AА") return 1;
                if (Reader.Decode("01001000\n01101001",true)!="Hi") return 2;
                if(Reader.Decode("0100100001101001",true)!="Hi") return 11;
                if(Reader.Decode("1101000010010000",true)!="А") return 12;
                if(Reader.Decode("0100 1000 0110 1001",true)!="Hi") return 13;
                if(Reader.Decode("01001000 xyz 01101001",true)!="Hi") return 14;
                if(Reader.Decode("01001000 0101 01101001",true)!="H\uFFFDi") return 15;
                if(Reader.Decode("01001000 11111111 01101001",true)!="H\uFFFDi") return 16;
                if(Reader.Decode("01001000 01101001 11010000",true)!="Hi\uFFFD") return 17;
                try { Reader.Decode("01001",true); return 3; } catch(FormatException) {}
                string sample="01001000 01101001 00100000 11010000 10010000";
                using (var image=new Bitmap(1400,120)) using(var g=Graphics.FromImage(image)) using(var font=new Font("Consolas",32,FontStyle.Bold)) {
                    g.Clear(Color.White);
                    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    g.DrawString(sample,font,Brushes.Black,12,20);
                    string ocr=Reader.Ocr(image);
                    if (Reader.Decode(ocr,true)!="Hi А") return 4;
                    g.Clear(Color.FromArgb(25,25,28));
                    g.DrawString(sample,font,Brushes.White,12,20);
                    ocr=Reader.Ocr(image);
                    if (Reader.Decode(ocr,true)!="Hi А") return 5;
                }
                return 0;
            } catch { return 6; }
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length>0 && args[0]=="--ui-smoke"){using(var form=new Reader()){return form.Controls.Count>=10 ? 0:8;}}
        Application.Run(new Reader());
        return 0;
    }
}
sealed class Selection : Form {
    Point start,end; bool dragging;
    public Rectangle Selected { get; private set; }
    public Selection() {
        FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual; Bounds=SystemInformation.VirtualScreen;
        ShowInTaskbar=false; TopMost=true; BackColor=Color.Black; Opacity=.36; Cursor=Cursors.Cross; DoubleBuffered=true; KeyPreview=true;
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        if(e.Button!=MouseButtons.Left) return;
        start=end=e.Location; dragging=true; Capture=true; Invalidate();
    }
    Rectangle Box(){return Rectangle.FromLTRB(Math.Min(start.X,end.X),Math.Min(start.Y,end.Y),Math.Max(start.X,end.X),Math.Max(start.Y,end.Y));}
    protected override void OnMouseMove(MouseEventArgs e) { if(dragging){end=e.Location;Invalidate();} }
    protected override void OnMouseUp(MouseEventArgs e) {
        if(!dragging || e.Button!=MouseButtons.Left) return;
        dragging=false; end=e.Location; Capture=false; var r=Box();
        if(r.Width<8||r.Height<8){ DialogResult=DialogResult.Cancel;Close();return; }
        Selected=new Rectangle(PointToScreen(r.Location),r.Size); DialogResult=DialogResult.OK; Close();
    }
    protected override void OnKeyDown(KeyEventArgs e) { if(e.KeyCode==Keys.Escape){DialogResult=DialogResult.Cancel;Close();} base.OnKeyDown(e); }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        using(var f=new Font("Segoe UI",18,FontStyle.Bold)) e.Graphics.DrawString("Выдели область с двоичным кодом   •   Esc — отмена",f,Brushes.White,20,20);
        if(dragging) using(var p=new Pen(Color.Cyan,3)) e.Graphics.DrawRectangle(p,Box());
    }
}
sealed class Reader : Form {
    const int WM_HOTKEY=0x312;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    readonly TextBox raw, result;
    readonly BinaryInputPanel inputPanel;
    readonly Label status;
    readonly Button capture, decode, copy;
    readonly ComboBox encoding;
    bool busy, registered, typingRegistered;
    static readonly string OcrScript = @"param()
$ErrorActionPreference='Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
Add-Type -AssemblyName System.Runtime.WindowsRuntime
[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime] > $null
[Windows.Storage.Streams.IRandomAccessStreamWithContentType,Windows.Storage.Streams,ContentType=WindowsRuntime] > $null
[Windows.Graphics.Imaging.BitmapDecoder,Windows.Graphics.Imaging,ContentType=WindowsRuntime] > $null
[Windows.Graphics.Imaging.SoftwareBitmap,Windows.Graphics.Imaging,ContentType=WindowsRuntime] > $null
[Windows.Media.Ocr.OcrEngine,Windows.Foundation,ContentType=WindowsRuntime] > $null
[Windows.Media.Ocr.OcrResult,Windows.Foundation,ContentType=WindowsRuntime] > $null
[Windows.Globalization.Language,Windows.Globalization,ContentType=WindowsRuntime] > $null
$asTask = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.IsGenericMethodDefinition -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select-Object -First 1
function Await($operation, $type) {
    $task = $asTask.MakeGenericMethod($type).Invoke($null, @($operation))
    $task.GetAwaiter().GetResult()
}
$file = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($env:BINARY_READER_IMAGE)) ([Windows.Storage.StorageFile])
$stream = Await ($file.OpenReadAsync()) ([Windows.Storage.Streams.IRandomAccessStreamWithContentType])
try {
    $decoder = Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
    $bitmap = Await ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
    try {
        $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage([Windows.Globalization.Language]::new('en-US'))
        if ($null -eq $engine) { $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages() }
        if ($null -eq $engine) { throw 'Windows OCR language not installed' }
        $result = Await ($engine.RecognizeAsync($bitmap)) ([Windows.Media.Ocr.OcrResult])
        foreach ($line in $result.Lines) { [Console]::WriteLine($line.Text) }
    } finally { if ($null -ne $bitmap) { $bitmap.Dispose() } }
} finally { if ($null -ne $stream) { $stream.Dispose() } }
";
    public Reader() {
        Text="Binary Tools — ввод и перевод";
        ClientSize=new Size(670,640); MinimumSize=new Size(686,679);
        StartPosition=FormStartPosition.CenterScreen; BackColor=Color.FromArgb(23,26,32); ForeColor=Color.WhiteSmoke; Font=new Font("Segoe UI",10);
        var heading=new Label {Text="Двоичный код → текст",Font=new Font("Segoe UI Semibold",17),Location=new Point(17,12),AutoSize=true};
        capture=Button("Выбрать область экрана",17,52,265); capture.Click+=async(s,e)=>await CaptureArea();
        decode=Button("Перевести",292,52,130); decode.Click+=(s,e)=>ShowDecoded();
        encoding=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Location=new Point(435,56),Size=new Size(218,28)};
        encoding.Items.AddRange(new object[]{"UTF-8 / ASCII","Windows-1251"}); encoding.SelectedIndex=0; encoding.SelectedIndexChanged+=(s,e)=>{if(raw!=null&&!busy)ShowDecoded();};
        var lbl1=new Label {Text="Распознанный код (можно исправить или вставить вручную)",Location=new Point(17,103),AutoSize=true};
        raw=TextField(17,128,636,122,false);
        var lbl2=new Label {Text="Расшифрованный текст",Location=new Point(17,264),AutoSize=true};
        result=TextField(17,290,636,119,true);
        copy=Button("Копировать текст",17,425,175); copy.Click+=(s,e)=>{if(result.Text.Length>0)try{Clipboard.SetText(result.Text);status.Text="Скопировано.";}catch{status.Text="Буфер обмена занят."; }};
        status=new Label {Text="Ctrl+Shift+F11 • выделение области • Esc — отмена",Location=new Point(204,426),Size=new Size(448,44),ForeColor=Color.LightGray};
        Controls.AddRange(new Control[]{heading,capture,decode,encoding,lbl1,raw,lbl2,result,copy,status});
        foreach(Control control in Controls) control.Top+=160;
        inputPanel=new BinaryInputPanel { Location=new Point(17,12), Size=new Size(636,147) };
        Controls.Add(inputPanel);
        raw.Enter+=(s,e)=>inputPanel.SetEnabled(false);
        raw.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right; result.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;
        copy.Anchor=AnchorStyles.Bottom|AnchorStyles.Left; status.Anchor=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
    }
    Button Button(string caption,int x,int y,int width){return new Button {Text=caption,Location=new Point(x,y),Size=new Size(width,38),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(45,50,62),ForeColor=Color.WhiteSmoke};}
    TextBox TextField(int x,int y,int w,int h,bool readOnly) {return new TextBox {Multiline=true,ScrollBars=ScrollBars.Vertical,ReadOnly=readOnly,Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Consolas",12),BackColor=Color.FromArgb(37,41,49),ForeColor=Color.WhiteSmoke};}
    protected override void OnShown(EventArgs e) {base.OnShown(e);registered=RegisterHotKey(Handle,1,2|4|0x4000,0x7A); typingRegistered=RegisterHotKey(Handle,2,2|4|0x4000,0x7B); if(!typingRegistered)Text+=" (F12 занята)";if(!registered)status.Text="Горячая клавиша занята. Используй кнопку.";}
    protected override void OnFormClosed(FormClosedEventArgs e){inputPanel.SetEnabled(false);if(registered)UnregisterHotKey(Handle,1);if(typingRegistered)UnregisterHotKey(Handle,2);base.OnFormClosed(e);}
    protected override void WndProc(ref Message m) { if(m.Msg==WM_HOTKEY && m.WParam.ToInt32()==1) { BeginInvoke(new Action(async()=>await CaptureArea())); } else if(m.Msg==WM_HOTKEY && m.WParam.ToInt32()==2 && !busy) inputPanel.Toggle(); base.WndProc(ref m); }
    public static string Decode(string value,bool utf8) {
        string warning; return DecodeDetailed(value,utf8,out warning);
    }
    public static string DecodeDetailed(string value,bool utf8,out string warning) {
        var tokens=new System.Collections.Generic.List<string>();
        var token=new StringBuilder(); int corrected=0, discarded=0, incomplete=0;
        foreach(char c in value) {
            char bit='\0';
            if(c=='0'||c=='1') bit=c;
            else if("OoОоeEøØΟο".IndexOf(c)>=0){bit='0'; corrected++;}
            else if("Il|Іі".IndexOf(c)>=0){bit='1'; corrected++;}
            else if(!Char.IsWhiteSpace(c)&&c!='-'&&c!='_'&&c!=','&&c!=';'&&c!=':') discarded++;
            if(bit!='\0') token.Append(bit);
            else if(token.Length>0){tokens.Add(token.ToString());token.Clear();}
        }
        if(token.Length>0) tokens.Add(token.ToString());
        string flat=String.Concat(tokens.ToArray());
        if(flat.Length<8) throw new FormatException("Нужно хотя бы восемь бит для одного байта.");
        Encoding enc=utf8 ? (Encoding)new UTF8Encoding(false,false):Encoding.GetEncoding(1251);
        string decoded=null;
        if(flat.Length%8==0){
            try{
                byte[] whole=new byte[flat.Length/8];
                for(int i=0;i<whole.Length;i++)whole[i]=Convert.ToByte(flat.Substring(i*8,8),2);
                decoded=(utf8?(Encoding)new UTF8Encoding(false,true):enc).GetString(whole);
            }catch(DecoderFallbackException){}
        }
        if(decoded==null){
            var bytes=new System.Collections.Generic.List<byte>();
            var output=new StringBuilder();
            var pending=new StringBuilder();
            Action flushBytes=()=>{if(bytes.Count>0){output.Append(enc.GetString(bytes.ToArray()));bytes.Clear();}};
            Action<string> emit=part=>{
                for(int i=0;i+8<=part.Length;i+=8)bytes.Add(Convert.ToByte(part.Substring(i,8),2));
                if(part.Length%8!=0){incomplete+=part.Length%8;flushBytes();output.Append('\uFFFD');}
            };
            foreach(string segment in tokens){
                if(segment.Length%8==0){
                    if(pending.Length>0){emit(pending.ToString());pending.Clear();}
                    emit(segment);
                }else{
                    pending.Append(segment);
                    if(pending.Length%8==0){emit(pending.ToString());pending.Clear();}
                }
            }
            if(pending.Length>0)emit(pending.ToString());
            flushBytes(); decoded=output.ToString();
        }
        int replacements=decoded.Count(c=>c=='\uFFFD');
        warning=(corrected+discarded+incomplete+replacements>0)
          ? "Частичное восстановление: исправлено похожих символов "+corrected+", пропущено лишних "+discarded+", неполных бит "+incomplete+", повреждённых символов "+replacements+"."
          : "";
        return decoded;
    }
    void ShowDecoded() {
        try{
            string warning;result.Text=DecodeDetailed(raw.Text,encoding.SelectedIndex==0,out warning);
            status.Text=warning.Length==0 ? "Готово. Код распознан; при необходимости поправь цифры." : warning;
        }
        catch(FormatException e){result.Clear();status.Text=e.Message;}
    }

    public static string Ocr(Bitmap source) {
        string temp=Path.Combine(Path.GetTempPath(),"BinaryReader-"+Guid.NewGuid().ToString("N")+".png");
        try {
            double scale=Math.Min(2.0,3500.0/Math.Max(source.Width,source.Height));
            using(var res=new Bitmap(Math.Max(1,(int)(source.Width*scale)),Math.Max(1,(int)(source.Height*scale)),PixelFormat.Format24bppRgb))
            using(var g=Graphics.FromImage(res)) {
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(source,0,0,res.Width,res.Height);res.Save(temp,ImageFormat.Png);
            }
            string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"System32","WindowsPowerShell","v1.0","powershell.exe");
            var info=new ProcessStartInfo(exe,"-NoLogo -NoProfile -NonInteractive -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(OcrScript))) {
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8
            };
            info.EnvironmentVariables["BINARY_READER_IMAGE"]=temp;
            using(var p=Process.Start(info)) {
                var outTask=p.StandardOutput.ReadToEndAsync();var errTask=p.StandardError.ReadToEndAsync();
                if(!p.WaitForExit(30000)){try{p.Kill();}catch{}throw new Exception("Windows OCR не завершился вовремя.");}
                string output=outTask.GetAwaiter().GetResult();string errors=errTask.GetAwaiter().GetResult();
                if(p.ExitCode!=0) throw new Exception("Windows OCR не сработал. "+(errors.Length>240?errors.Substring(0,240):errors));
                return output.Trim();
            }
        } finally {try{File.Delete(temp);}catch{}}
    }
    async Task CaptureArea() {
        if(busy)return;
        busy=true; inputPanel.SetEnabled(false);capture.Enabled=false;decode.Enabled=false;Hide();
        try {
            Rectangle area;
            using(var selection=new Selection()) {
                if(selection.ShowDialog()!=DialogResult.OK){status.Text="Выделение отменено.";return;}
                area=selection.Selected;
            }
            await Task.Delay(250);
            if(area.Width>16000||area.Height>16000||(long)area.Width*area.Height>50000000)throw new Exception("Слишком большая область.");
            using(var bmp=new Bitmap(area.Width,area.Height,PixelFormat.Format32bppArgb)) {
                using(var g=Graphics.FromImage(bmp)) g.CopyFromScreen(area.Location,Point.Empty,area.Size);
                Show();Activate();status.Text="Распознаю двоичный код…";
                raw.Text=await Task.Run(()=>Ocr(bmp));
                ShowDecoded();
            }
        }catch(Exception e){status.Text=e.Message;result.Clear();}
        finally{busy=false;capture.Enabled=true;decode.Enabled=true;if(!IsDisposed){Show();Activate();}}
    }
}
internal sealed class BinaryInputPanel : UserControl {
    const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105, WM_HOTKEY = 0x312;
    const int VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12, VK_CAPITAL = 0x14, VK_LWIN = 0x5B, VK_RWIN = 0x5C;
    const int HOTKEY = 1;
    const uint MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_NOREPEAT = 0x4000, KEYEVENTF_UNICODE = 4, KEYEVENTF_KEYUP = 2;
    delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] struct KBD { public uint vk, scan, flags, time; public UIntPtr info; }
    [StructLayout(LayoutKind.Sequential)] public struct KEY { public ushort vk, scan; public uint flags, time; public UIntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] public struct MOUSE { public int dx,dy; public uint data,flags,time; public UIntPtr extra; }
    [StructLayout(LayoutKind.Explicit)] public struct UNION { [FieldOffset(0)] public KEY key; [FieldOffset(0)] public MOUSE mouse; }
    [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public UNION data; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int left,top,right,bottom; }
    [StructLayout(LayoutKind.Sequential)] struct GUIINFO { public uint size, flags; public IntPtr active, focus, capture, menuOwner, moveSize, caret; public RECT caretRect; }
    [DllImport("user32.dll", SetLastError=true)] static extern IntPtr SetWindowsHookEx(int type, HookProc function, IntPtr module, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern short GetKeyState(int key);
    [DllImport("user32.dll")] static extern bool GetKeyboardState(byte[] state);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, IntPtr process);
    [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint thread);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int ToUnicodeEx(uint key,uint scan,byte[] state,StringBuilder buffer,int length,uint flags,IntPtr layout);
    [DllImport("user32.dll",SetLastError=true)] static extern uint SendInput(uint count, INPUT[] list, int size);
    [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread,ref GUIINFO info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,StringBuilder name,int max);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetWindowLong(IntPtr hwnd,int index);
    HookProc callback;
    IntPtr hook;
    bool enabled;
    readonly bool[] suppressed = new bool[256];
    readonly Label status, detail;
    readonly Button toggle;
    public BinaryInputPanel() {
        
        Size = new Size(636, 147);
        
        
        
        
        BackColor = Color.FromArgb(23, 26, 32);
        ForeColor = Color.WhiteSmoke;
        Font = new Font("Segoe UI", 10);
        status = new Label { Location = new Point(0,3), Size = new Size(371,31), Font = new Font("Segoe UI Semibold", 16) };
        detail = new Label { Location = new Point(0,39), Size = new Size(636,48), Text = "UTF-8: A → 01000001\nРусские буквы — по два байта. Ctrl+Shift+F12 — переключить." };
        toggle = new Button { Location = new Point(388,3), Size = new Size(248,37), FlatStyle = FlatStyle.Flat, BackColor=Color.FromArgb(45,50,62), ForeColor=Color.White };
        toggle.Click += (s,e) => SetEnabled(!enabled);
        var test = new TextBox { Location = new Point(0,88), Size = new Size(636,27), Font = new Font("Consolas", 10), ForeColor=Color.WhiteSmoke, BackColor=Color.FromArgb(45,50,62) };
        var note = new Label { Location = new Point(0,117), Size = new Size(636,29), ForeColor=Color.LightGray, Text="Тестовое поле выше. Отключай перед вводом паролей. Ничего не записывается и не отправляется." };
        Controls.AddRange(new Control[] {status,detail,toggle,test,note});
        SetEnabled(false);
        callback = HandleKey;
    }
    public void SetEnabled(bool on) {
        if (on && hook == IntPtr.Zero) {
            hook = SetWindowsHookEx(WH_KEYBOARD_LL,callback,GetModuleHandle(null),0);
            if (hook == IntPtr.Zero) { on = false; MessageBox.Show("Не удалось включить преобразование. Обычный ввод сохранён."); }
        }
        enabled = on;
        status.Text = enabled ? "● ДВОИЧНЫЙ ВВОД ВКЛЮЧЁН" : "○ ОБЫЧНЫЙ ВВОД";
        status.ForeColor = enabled ? Color.FromArgb(95,222,148) : Color.LightGray;
        toggle.Text = enabled ? "Выключить" : "Включить двоичный ввод";
        if (!enabled && hook != IntPtr.Zero && !suppressed.Any(x => x)) {
            UnhookWindowsHookEx(hook); hook = IntPtr.Zero;
        }
    }
    public void Toggle() { SetEnabled(!enabled); }
    protected override void Dispose(bool disposing) {
        enabled = false;
        if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
        base.Dispose(disposing);
    }    static bool Down(int k) { return (GetAsyncKeyState(k) & 0x8000) != 0; }
    public static string Encode(string value) {
        return String.Join(" ",Encoding.UTF8.GetBytes(value).Select(b=>Convert.ToString(b,2).PadLeft(8,'0'))) + " ";
    }
    static bool NativePassword(uint thread) {
        var gi=new GUIINFO { size=(uint)Marshal.SizeOf(typeof(GUIINFO)) };
        if (!GetGUIThreadInfo(thread,ref gi) || gi.focus==IntPtr.Zero) return false;
        var name=new StringBuilder(128);
        GetClassName(gi.focus,name,name.Capacity);
        return name.ToString().IndexOf("Edit",StringComparison.OrdinalIgnoreCase)>=0 && (GetWindowLong(gi.focus,-16)&0x20)!=0;
    }
    IntPtr HandleKey(int code, IntPtr w, IntPtr l) {
        if (code < 0) return CallNextHookEx(hook,code,w,l);
        var k=(KBD)Marshal.PtrToStructure(l,typeof(KBD));
        if ((k.flags&0x10)!=0 || k.vk>=256) return CallNextHookEx(hook,code,w,l);
        int message=w.ToInt32();
        int vk=(int)k.vk;
        if (message==WM_KEYUP || message==WM_SYSKEYUP) {
            if (suppressed[vk]) { suppressed[vk]=false; if(!enabled && !suppressed.Any(x=>x)) BeginInvoke(new Action(()=>SetEnabled(false))); return new IntPtr(1); }
            return CallNextHookEx(hook,code,w,l);
        }
        if (!enabled || message!=WM_KEYDOWN || Down(VK_CONTROL) || Down(VK_MENU) || Down(VK_LWIN) || Down(VK_RWIN) ||
            vk==VK_SHIFT || vk==0xA0 || vk==0xA1 || vk==VK_CAPITAL)
            return CallNextHookEx(hook,code,w,l);
        try {
            IntPtr fg=GetForegroundWindow();
            if (fg==IntPtr.Zero) return CallNextHookEx(hook,code,w,l);
            uint thread=GetWindowThreadProcessId(fg,IntPtr.Zero);
            if (NativePassword(thread)) {
                BeginInvoke(new Action(()=>SetEnabled(false)));
                return CallNextHookEx(hook,code,w,l);
            }
            var state=new byte[256];
            GetKeyboardState(state);
            foreach (int mod in new int[]{VK_SHIFT,0xA0,0xA1,VK_CONTROL,0xA2,0xA3,VK_MENU,0xA4,0xA5}) state[mod]=(byte)(Down(mod)?0x80:0);
            state[VK_CAPITAL]=(byte)(GetKeyState(VK_CAPITAL)&1);
            state[vk]|=0x80;
            var buf=new StringBuilder(16);
            int n=ToUnicodeEx(k.vk,k.scan,state,buf,buf.Capacity,4,GetKeyboardLayout(thread));
            if (n<=0 || n>buf.Length) return CallNextHookEx(hook,code,w,l);
            string printable=buf.ToString(0,n);
            if (printable.Any(c=>Char.IsControl(c))) return CallNextHookEx(hook,code,w,l);
            string binary=Encode(printable);
            var inputs=new INPUT[binary.Length*2];
            for(int i=0;i<binary.Length;i++) {
                inputs[2*i]=new INPUT {type=1,data=new UNION {key=new KEY {scan=binary[i],flags=KEYEVENTF_UNICODE}}};
                inputs[2*i+1]=new INPUT {type=1,data=new UNION {key=new KEY {scan=binary[i],flags=KEYEVENTF_UNICODE|KEYEVENTF_KEYUP}}};
            }
            uint inserted=SendInput((uint)inputs.Length,inputs,Marshal.SizeOf(typeof(INPUT)));
            if (inserted!=(uint)inputs.Length) { BeginInvoke(new Action(()=>SetEnabled(false))); if(inserted==0) return CallNextHookEx(hook,code,w,l); }
            suppressed[vk]=true;
            return new IntPtr(1);
        } catch { BeginInvoke(new Action(()=>SetEnabled(false))); return CallNextHookEx(hook,code,w,l); }
    }
}