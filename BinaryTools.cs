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

[assembly:System.Reflection.AssemblyVersion("3.1.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("3.1.0.0")]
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
                for(int b=2;b<=64;b++){
                    string warning;string original="Hello Привет!";
                    string encoded=NumericCodec.Encode(original,b);
                    if(NumericCodec.Decode(encoded,b,true,out warning)!=original)return 30+b;
                    if(NumericCodec.Decode(encoded.Replace(" ",""),b,true,out warning)!=original)return 100+b;
                }
                {string w;if(NumericCodec.Decode("41 D0 90",16,true,out w)!="AА"||NumericCodec.Decode("065 208 144",10,true,out w)!="AА"||NumericCodec.Decode("101 320 220",8,true,out w)!="AА")return 110;}

                foreach(int standard in new int[]{2,8,10,16}){
                    string phrase="Hello Привет!"; string w;
                    string auto=AutoRadix.Decode(NumericCodec.Encode(phrase,standard),2,true,out w);
                    if(auto!=phrase)return 140+standard;
                }
                {string w;if(AutoRadix.Decode("0x41 D0 90",2,true,out w)!="AА")return 160;
                if(AutoRadix.Decode("41",2,true,out w).Length==0||!w.Contains(Ui.Possible.ToString()))return 161;}
                for(int i=0;i<5;i++){double angle=(-90+i*72)*Math.PI/180;var pt=new Point((int)(100*Math.Cos(angle)),(int)(100*Math.Sin(angle)));if(RadialOverlay.Sector(Point.Empty,pt)!=i)return 210+i;}if(RadialOverlay.Sector(Point.Empty,new Point(3,3))!=-1)return 216;
                {string w;
                    string mixed=NumericCodec.Encode("Привет ",2)+NumericCodec.Encode("друг ",10)+NumericCodec.Encode("мир",16);
                    if(AutoRadix.Decode(mixed,2,true,out w)!="Привет друг мир")return 217;
                    string separated=NumericCodec.Encode("Hello",2).Trim()+"\n"+NumericCodec.Encode("Привет",16).Trim();
                    if(AutoRadix.Decode(separated,2,true,out w)!="Hello\r\nПривет")return 218;
                    string explicitMixed="BIN: "+NumericCodec.Encode("A ",2)+"DEC: "+NumericCodec.Encode("Б ",10)+"HEX: "+NumericCodec.Encode("C",16);
                    if(AutoRadix.Decode(explicitMixed,2,true,out w)!="A Б C")return 219;
                    string sameBase="0xD0 0x90";
                    if(AutoRadix.Decode(sameBase,2,true,out w)!="А")return 223;
                    if(AutoRadix.Decode("01000001 066 43",2,true,out w)!="ABC")return 224;
                    if(AutoRadix.Decode("01000001 42",2,true,out w)!="AB")return 225;
                }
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
        if(args.Length>0 && args[0]=="--ui-smoke"){using(var form=new Reader()){var input=form.Controls.OfType<BinaryInputPanel>().Single();var button=input.Controls.OfType<RoundedButton>().Single();if(input.Controls.Cast<Control>().Any(c=>c!=button&&c.Bounds.IntersectsWith(button.Bounds)))return 9;return form.Controls.Count>=6 ? 0:8;}}
        if(args.Contains("--selection-smoke")){
            int exit=230;string diagnostics="";
            using(var reader=new Reader()){reader.PreviewMode=true;
                using(var test=new Form()){test.Text="Binary Tools — тест выделения";test.StartPosition=FormStartPosition.CenterScreen;test.Size=new Size(420,150);test.TopMost=true;
                    var edit=new TextBox{Location=new Point(20,30),Width=360,Text="Привет"};test.Controls.Add(edit);
                    test.Shown+=async(sender,e)=>{try{test.Activate();await Task.Delay(350);bool bin=await reader.TestReplacement(test,edit,2);bool hex=await reader.TestReplacement(test,edit,16);diagnostics="BIN="+bin+" HEX="+hex+" "+reader.SelectionTrace;exit=bin&&hex?0:231;}catch(Exception ex){diagnostics=ex.GetType().Name;exit=232;}finally{File.WriteAllText(Path.Combine(Path.GetTempPath(),"BinaryTools-selection-test.txt"),diagnostics);test.Close();}};
                    Application.Run(test);
                }
            }return exit;
        }
        if(args.Contains("--radial-smoke")){
            int result=220;Point original=Cursor.Position;
            using(var test=new Form{Text="Binary Tools — тест жеста",StartPosition=FormStartPosition.CenterScreen,Size=new Size(600,380),TopMost=true}){
                var label=new Label{Text="Проверка Ctrl+Shift+ПКМ",AutoSize=true,Location=new Point(20,30)};test.Controls.Add(label);
                test.Shown+=async(sender,e)=>{int chosen=0;try{test.Activate();await Task.Delay(300);Point start=test.PointToScreen(new Point(220,160));Cursor.Position=start;
                    using(var gesture=new RadialGesture(test,()=>true,b=>chosen=b)){
                        if(!gesture.Installed)throw new InvalidOperationException();
                        if(!BinaryInputPanel.GestureTestInput(true,true))throw new InvalidOperationException();await Task.Delay(100);
                        if(!BinaryInputPanel.GestureTestInput(false,true))throw new InvalidOperationException();await Task.Delay(250);
                        Cursor.Position=new Point(start.X+100,start.Y);await Task.Delay(350);
                        BinaryInputPanel.GestureTestInput(false,false);await Task.Delay(200);
                    }result=chosen==8?0:221;
                }catch{result=222;}finally{BinaryInputPanel.GestureTestInput(false,false);BinaryInputPanel.GestureTestInput(true,false);Cursor.Position=original;test.Close();}};
                Application.Run(test);
            }return result;
        }
        Application.Run(new Reader(args.Contains("--startup")));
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
        using(var f=new Font("Segoe UI",18,FontStyle.Bold)) e.Graphics.DrawString(Ui.AreaHint,f,Brushes.White,20,20);
        if(dragging) using(var p=new Pen(Color.Cyan,3)) e.Graphics.DrawRectangle(p,Box());
    }
}
sealed class Reader : Form {
    const int WM_HOTKEY=0x312;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    readonly DarkTextBox raw, result;
    readonly BinaryInputPanel inputPanel;
    readonly Label status;
    readonly Button capture, decode, copy;
    readonly DarkCombo encoding;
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
    readonly DarkCombo radix, decodeRadix;
    int CurrentRadix { get { return ((RadixChoice)radix.SelectedItem).Value; } }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);try{int one=1;DwmSetWindowAttribute(Handle,20,ref one,4);}catch{}}
    public Reader():this(false){}
    public Reader(bool startup):this(startup,WidgetPrefs.Load()){}
    internal Reader(bool startup,WidgetPrefs initialPrefs){initialStartup=startup;prefs=initialPrefs;Ui.Set(prefs.Language);Theme.Accent=WidgetPrefs.Accent(prefs.AccentIndex);
        Text="Binary Tools 3.1.0";FormBorderStyle=FormBorderStyle.None;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize=new Size(754,724); MinimumSize=Size.Empty;
        StartPosition=FormStartPosition.CenterScreen; BackColor=Theme.Background; ForeColor=Theme.Text; Font=Theme.Font(10);
        var title=new PixelTitle{Location=new Point(24,13),Size=new Size(300,42)};title.MouseDown+=DragWindow;
        var sub=Theme.Label(Ui.Subtitle,26,53,380,25,10,false,true);
        var baseLabel=Theme.Label(Ui.InputBase,430,13,300,20,9,true,true);
        radix=Theme.Combo(430,34,300);
        foreach(int b in new int[]{2,8,10,16})radix.Items.Add(new RadixChoice(b,b==2?Ui.Binary:b==8?Ui.Octal:b==10?Ui.Decimal:Ui.Hex));
        for(int b=3;b<=64;b++)if(b!=8&&b!=10&&b!=16){int n=b;radix.Items.Add(new RadixChoice(n,new Func<string>(()=>"BASE "+n+Ui.BaseWord+n)));}
        radix.SelectedIndex=0;radix.Anchor=AnchorStyles.Top|AnchorStyles.Right;baseLabel.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        inputPanel=new BinaryInputPanel {Location=new Point(22,88),Size=new Size(710,168),Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right};
        var card=new RoundedPanel{Location=new Point(22,270),Size=new Size(710,396),BackColor=Theme.Card,Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right};
        var heading=Theme.Label(Ui.Decoder,16,13,465,32,17,true);
        var tip=Theme.Label(Ui.DecoderHint,18,47,650,25,10,false,true);
        capture=Button(Ui.CaptureF11,16,77,218,true);capture.Click+=async(s,e)=>await CaptureArea();
        decode=Button(Ui.Decode,243,77,112,false);decode.Click+=(s,e)=>ShowDecoded();
        encoding=Theme.Combo(365,81,148);encoding.Items.AddRange(new object[]{"UTF-8 / ASCII","Windows-1251"});encoding.SelectedIndex=0;
        decodeRadix=Theme.Combo(523,81,170);
        decodeRadix.Items.Add(new RadixChoice(0,Ui.AutoBase));
        foreach(object option in radix.Items){var choice=(RadixChoice)option;decodeRadix.Items.Add(new RadixChoice(choice.Value,AutoRadix.Name(choice.Value)));}
        decodeRadix.SelectedIndex=0;
        var lbl1=Theme.Label(Ui.Raw,17,126,650,22,9,true,true);
        raw=TextField(16,150,677,77,false);
        var lbl2=Theme.Label(Ui.Decoded,17,239,650,22,9,true,true);
        result=TextField(16,263,677,68,true);
        copy=Button(Ui.Copy,16,344,201,false);copy.Click+=(s,e)=>{if(result.Text.Length>0)try{Clipboard.SetText(result.Text);status.Text=Ui.Copied;}catch{status.Text=Ui.BusyClipboard; }};
        status=Theme.Label(Ui.CaptureHint,230,344,461,46,9,false,true);
        status.Tag=null;
        card.Controls.AddRange(new Control[]{heading,tip,capture,decode,encoding,decodeRadix,lbl1,raw,lbl2,result,copy,status});
        Controls.AddRange(new Control[]{title,sub,baseLabel,radix,inputPanel,card});decoderCard=card;
        foreach(Control c in Controls)c.Top+=36;MakeChrome();
        raw.Enter+=(s,e)=>inputPanel.SetEnabled(false);
        raw.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;result.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;
        copy.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;status.Anchor=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        encoding.SelectedIndexChanged+=(s,e)=>{if(raw.Text.Length>0&&!busy)ShowDecoded();};
        radix.SelectedIndexChanged+=(s,e)=>{inputPanel.SetRadix(CurrentRadix);SavePrefs();};
        decodeRadix.SelectedIndexChanged+=(s,e)=>{if(raw.Text.Length>0&&!busy)ShowDecoded();};
        for(int i=0;i<radix.Items.Count;i++)if(((RadixChoice)radix.Items[i]).Value==prefs.Radix){radix.SelectedIndex=i;break;}
        inputPanel.SetRadix(CurrentRadix);CaptureLayout(this);ApplySettings();
        if(prefs.X!=int.MinValue&&prefs.Y!=int.MinValue&&Screen.AllScreens.Any(sc=>sc.WorkingArea.Contains(new Point(prefs.X+50,prefs.Y+20)))){StartPosition=FormStartPosition.Manual;Location=new Point(prefs.X,prefs.Y);}
    }
    Button Button(object caption,int x,int y,int width,bool primary){var b=new RoundedButton{Text=caption.ToString(),Tag=caption as Caption,Location=new Point(x,y),Size=new Size(width,38)};Theme.StyleButton(b,primary);return b;}
    DarkTextBox TextField(int x,int y,int w,int h,bool readOnly){return new DarkTextBox(true,readOnly){Location=new Point(x,y),Size=new Size(w,h)};}
    WidgetPrefs prefs;
    RoundedPanel decoderCard;
    Panel chrome;
    RoundedButton compactButton,compactScan;
    NotifyIcon tray;ContextMenuStrip trayMenu;ToolStripMenuItem trayMode;RadialGesture radialGesture;bool settingsOpen;
    bool initialStartup,forceExit,previewMode,replaceRegistered,ready;int appliedScale=100;
    public bool PreviewMode{get{return previewMode;}set{previewMode=value;}}
    [DllImport("user32.dll")]static extern bool ReleaseCapture();
    [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    void DragWindow(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left){ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);}}
    RoundedButton ChromeButton(object caption,int x,int width,Action action){var b=new RoundedButton{Text=caption.ToString(),Tag=caption as Caption,Location=new Point(x,5),Size=new Size(width,29),Anchor=AnchorStyles.Top|AnchorStyles.Right};Theme.StyleButton(b,false);b.Click+=(s,e)=>action();chrome.Controls.Add(b);return b;}
    void MakeChrome(){
        chrome=new Panel{Location=Point.Empty,Size=new Size(754,37),BackColor=Theme.Background,Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right};
        var caption=Theme.Label(Ui.Local,24,10,255,22,9,true,true);chrome.Controls.Add(caption);caption.MouseDown+=DragWindow;chrome.MouseDown+=DragWindow;
        compactScan=ChromeButton(Ui.Scan,362,78,async()=>await CaptureArea());
        compactButton=ChromeButton(Ui.Compact,447,105,()=>{prefs.Compact=!prefs.Compact;ApplyCompact();SavePrefs();});
        ChromeButton(Ui.Settings,559,97,()=>ShowSettings());ChromeButton("—",663,30,()=>MinimizeWidget());ChromeButton("×",700,30,()=>Close());
        Controls.Add(chrome);chrome.BringToFront();
        MouseDown+=DragWindow;Resize+=(s,e)=>{if(WindowState!=FormWindowState.Minimized)Shape.RoundControl(this,12);};Shape.RoundControl(this,12);
    }
    void SavePrefs(){if(previewMode||!ready)return;try{if(Visible&&WindowState==FormWindowState.Normal){prefs.X=Left;prefs.Y=Top;}prefs.Radix=CurrentRadix;prefs.Save();}catch{}}
    void ApplyCompact(){
        if(decoderCard==null)return;decoderCard.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;decoderCard.Visible=!prefs.Compact;compactScan.Visible=prefs.Compact;compactButton.Text=prefs.Compact?Ui.Expand:Ui.Compact;
        ClientSize=new Size(754*appliedScale/100,(prefs.Compact?306:724)*appliedScale/100);
        // The decoder's anchored controls retain their intended full-size card bounds.
        if(!prefs.Compact)decoderCard.Height=396*appliedScale/100;
        Shape.RoundControl(this,12);
    }
    readonly System.Collections.Generic.List<Control> layoutOrder=new System.Collections.Generic.List<Control>();
    readonly System.Collections.Generic.Dictionary<Control,Rectangle> layoutBounds=new System.Collections.Generic.Dictionary<Control,Rectangle>();
    readonly System.Collections.Generic.Dictionary<Control,float> layoutFontSize=new System.Collections.Generic.Dictionary<Control,float>();
    void CaptureLayout(Control root){foreach(Control c in root.Controls){layoutOrder.Add(c);layoutBounds[c]=c.Bounds;layoutFontSize[c]=c.Font.Size;CaptureLayout(c);}}
    void ApplyAbsoluteScale(int scale){
        if(scale==appliedScale)return;Point before=Location;float ratio=scale/100f;SuspendLayout();foreach(Control c in layoutOrder)c.SuspendLayout();
        appliedScale=scale;ClientSize=new Size(754*scale/100,724*scale/100);
        foreach(Control c in layoutOrder){Rectangle r=layoutBounds[c];c.Bounds=new Rectangle((int)Math.Round(r.X*ratio),(int)Math.Round(r.Y*ratio),(int)Math.Round(r.Width*ratio),(int)Math.Round(r.Height*ratio));c.Font=new Font(c.Font.FontFamily,Math.Max(7f,layoutFontSize[c]*ratio),c.Font.Style);}
        foreach(Control c in layoutOrder.AsEnumerable().Reverse())c.ResumeLayout(false);ResumeLayout(false);Location=before;
    }
    void ApplySettings(){
        if(!settingsOpen)Ui.Set(prefs.Language);Ui.RefreshCaptions(this);inputPanel.SetRadix(CurrentRadix);UpdateTray();
        Theme.Accent=WidgetPrefs.Accent(prefs.AccentIndex);TopMost=prefs.TopMost;Opacity=prefs.OpacityPercent/100d;
        ApplyAbsoluteScale(prefs.ScalePercent);
        ApplyCompact();RefreshRadial();Theme.StyleButton(capture,true);Theme.StyleButton(decode,false);Theme.StyleButton(copy,false);inputPanel.RefreshModeColors();foreach(var b in new Button[]{capture,decode,copy})b.Font=Theme.Font(10*appliedScale/100f,true);inputPanel.SetButtonScale(appliedScale);
        inputPanel.SetReservedHotkeys(prefs);inputPanel.SetHotkeyLabels(HotkeyText.Format(prefs.InputMods,prefs.InputVk),HotkeyText.Format(prefs.ReplaceMods,prefs.ReplaceVk));
        capture.Text=Ui.Area;Invalidate(true);
    }
    void ShowSettings(){if(busy)return;settingsOpen=true;inputPanel.SetEnabled(false);ShowWidget();UnregisterKeys();var old=prefs.Copy();
        using(var dlg=new SettingsDialog(prefs,value=>{prefs.OpacityPercent=value;Opacity=value/100d;SavePrefs();},value=>{prefs.ScalePercent=value;ApplySettings();SavePrefs();})){
            if(dlg.ShowDialog(this)!=DialogResult.OK){settingsOpen=false;ApplySettings();RegisterKeys();return;}prefs=dlg.Result;Ui.Set(prefs.Language);settingsOpen=false;
            try{if(old.Startup!=prefs.Startup||prefs.Startup)WidgetPrefs.SetStartup(prefs.Startup);}catch(Exception e){prefs.Startup=old.Startup;MessageBox.Show(Ui.StartupFailed+e.Message);}
            ApplySettings();if(!RegisterKeys()){
                prefs.InputVk=old.InputVk;prefs.CaptureVk=old.CaptureVk;prefs.ReplaceVk=old.ReplaceVk;prefs.InputMods=old.InputMods;prefs.CaptureMods=old.CaptureMods;prefs.ReplaceMods=old.ReplaceMods;
                RegisterKeys();ApplySettings();MessageBox.Show(Ui.Reserved);
            }if(old.Language!=prefs.Language&&raw.Text.Length>0&&result.Text.Length>0)ShowDecoded();SavePrefs();
        }
    }
    void UnregisterKeys(){if(registered)UnregisterHotKey(Handle,1);if(typingRegistered)UnregisterHotKey(Handle,2);if(replaceRegistered)UnregisterHotKey(Handle,3);registered=typingRegistered=replaceRegistered=false;}
    bool RegisterKeys(){if(previewMode)return true;UnregisterKeys();
        registered=RegisterHotKey(Handle,1,(uint)(prefs.CaptureMods|0x4000),(uint)prefs.CaptureVk);
        typingRegistered=RegisterHotKey(Handle,2,(uint)(prefs.InputMods|0x4000),(uint)prefs.InputVk);
        replaceRegistered=RegisterHotKey(Handle,3,(uint)(prefs.ReplaceMods|0x4000),(uint)prefs.ReplaceVk);
        bool ok=registered&&typingRegistered&&replaceRegistered;
        status.Text=ok?HotkeyText.Format(prefs.CaptureMods,prefs.CaptureVk)+Ui.CaptureShortcut+HotkeyText.Format(prefs.ReplaceMods,prefs.ReplaceVk)+Ui.SelectionShortcut:Ui.HotkeysBusy;
        return ok;
    }

    void RefreshRadial(){if(!ready||previewMode)return;if(prefs.RadialMenu&&radialGesture==null){radialGesture=new RadialGesture(this,()=>!busy&&!settingsOpen,ChooseRadix);if(!radialGesture.Installed){radialGesture.Dispose();radialGesture=null;status.Text=Ui.NoWheel;}}else if(!prefs.RadialMenu&&radialGesture!=null){radialGesture.Dispose();radialGesture=null;}}
    void ChooseRadix(int value){for(int i=0;i<radix.Items.Count;i++)if(((RadixChoice)radix.Items[i]).Value==value){radix.SelectedIndex=i;break;}}
    internal ContextMenuStrip BuildTrayMenu(){
        trayMenu=new ContextMenuStrip{BackColor=Theme.Card,ForeColor=Theme.Text,ShowImageMargin=false,Font=Theme.Font(10),Renderer=new DarkTrayRenderer()};
        trayMenu.Opened+=(s,e)=>Shape.RoundControl(trayMenu,8);trayMenu.SizeChanged+=(s,e)=>Shape.RoundControl(trayMenu,8);
        trayMenu.Items.Add(Ui.Open,null,(s,e)=>ShowWidget());trayMode=new ToolStripMenuItem(Ui.StartEncoding);trayMode.Click+=(s,e)=>inputPanel.Toggle();trayMenu.Items.Add(trayMode);
        trayMenu.Items.Add(Ui.DecodeArea,null,async(s,e)=>await CaptureArea());trayMenu.Items.Add(Ui.Settings,null,(s,e)=>ShowSettings());trayMenu.Items.Add(new ToolStripSeparator());trayMenu.Items.Add(Ui.Exit,null,(s,e)=>{forceExit=true;Close();});
        return trayMenu;
    }
    void MakeTray(){if(previewMode||tray!=null)return;BuildTrayMenu();
        tray=new NotifyIcon{Icon=Icon,Text=Ui.PlainTray,ContextMenuStrip=trayMenu,Visible=true};tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)ShowWidget();};inputPanel.ModeChanged+=(s,e)=>UpdateTray();UpdateTray();
    }
    void UpdateTray(){if(trayMenu==null)return;trayMenu.Items[0].Text=Ui.Open;trayMenu.Items[2].Text=Ui.DecodeArea;trayMenu.Items[3].Text=Ui.Settings;trayMenu.Items[5].Text=Ui.Exit;trayMode.Text=inputPanel.ModeEnabled?Ui.StopEncoding:Ui.StartEncoding;if(tray!=null)tray.Text=inputPanel.ModeEnabled?Ui.ActiveTray:Ui.PlainTray;}
    void HideWidget(){SavePrefs();Hide();}
    void ShowWidget(){Show();WindowState=FormWindowState.Normal;Activate();}
    void MinimizeWidget(){if(prefs.MinimizeTray)HideWidget();else WindowState=FormWindowState.Minimized;}
    protected override void OnShown(EventArgs e){base.OnShown(e);if(previewMode)return;ready=true;RegisterKeys();MakeTray();RefreshRadial();if(initialStartup&&prefs.StartHidden)BeginInvoke(new Action(HideWidget));}
    protected override void OnFormClosing(FormClosingEventArgs e){if(!previewMode&&!forceExit&&prefs.CloseTray&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HideWidget();return;}SavePrefs();base.OnFormClosing(e);}
    protected override void OnFormClosed(FormClosedEventArgs e){inputPanel.SetEnabled(false);if(registered)UnregisterHotKey(Handle,1);if(typingRegistered)UnregisterHotKey(Handle,2);if(replaceRegistered)UnregisterHotKey(Handle,3);if(tray!=null){tray.Visible=false;tray.Dispose();}if(trayMenu!=null)trayMenu.Dispose();if(radialGesture!=null){radialGesture.Dispose();radialGesture=null;}base.OnFormClosed(e);}
    protected override void WndProc(ref Message m){if(m.Msg==WM_HOTKEY){int id=m.WParam.ToInt32();if(id==1)BeginInvoke(new Action(async()=>await CaptureArea()));else if(id==2&&!busy)inputPanel.Toggle();else if(id==3&&!busy)BeginInvoke(new Action(async()=>await ReplaceSelection()));}base.WndProc(ref m);}
    internal string SelectionTrace="";
    void TraceSelection(string stage){if(previewMode)SelectionTrace+=stage;}
    internal async Task<bool> TestReplacement(Form test,TextBox edit,int radixValue){
        if(GetForegroundWindow()!=test.Handle){TraceSelection(" foreground-mismatch");return false;}
        for(int i=0;i<radix.Items.Count;i++)if(((RadixChoice)radix.Items[i]).Value==radixValue){radix.SelectedIndex=i;break;}
        edit.Text="Привет";edit.Focus();edit.SelectAll();await Task.Delay(120);
        if(GetForegroundWindow()!=test.Handle){TraceSelection(" foreground-mismatch");return false;}
        await ReplaceSelection();return edit.Text==NumericCodec.Encode("Привет",radixValue).TrimEnd();
    }
    async Task ReplaceSelection(){
        if(busy){TraceSelection(" busy");return;}busy=true;inputPanel.SetEnabled(false);var target=GetForegroundWindow();IDataObject original=null;uint copied=0,own=0;
        try{
            if(target==IntPtr.Zero||BinaryInputPanel.IsPasswordFocus()){TraceSelection(" target-invalid");return;}
            for(int i=0;i<35&&(GetAsyncKeyState(0x11)<0||GetAsyncKeyState(0x10)<0||GetAsyncKeyState(0x12)<0||GetAsyncKeyState(0x5B)<0||GetAsyncKeyState(0x5C)<0);i++)await Task.Delay(40);
            if(GetAsyncKeyState(0x11)<0||GetAsyncKeyState(0x10)<0||GetAsyncKeyState(0x12)<0||GetAsyncKeyState(0x5B)<0||GetAsyncKeyState(0x5C)<0||GetForegroundWindow()!=target){TraceSelection(" modifier-or-focus");return;}
            try{original=Clipboard.GetDataObject();}catch{TraceSelection(" clipboard-busy");return;}
            uint before=GetClipboardSequenceNumber();if(!BinaryInputPanel.SendCtrlChord(0x43)){TraceSelection(" copy-injection-failed");return;}
            for(int i=0;i<12&&GetClipboardSequenceNumber()==before;i++)await Task.Delay(45);
            copied=GetClipboardSequenceNumber();if(copied==before){TraceSelection(" copy-not-changed");copied=0;return;}if(GetForegroundWindow()!=target||!Clipboard.ContainsText()){TraceSelection(" copy-no-text-or-focus");return;}
            string selected=Clipboard.GetText();if(String.IsNullOrEmpty(selected)){TraceSelection(" selection-empty");return;}
            if(GetForegroundWindow()!=target||GetClipboardSequenceNumber()!=copied){TraceSelection(" changed");return;}
            string encoded=NumericCodec.Encode(selected,CurrentRadix).TrimEnd();Clipboard.SetText(encoded);own=GetClipboardSequenceNumber();
            if(GetForegroundWindow()==target){if(BinaryInputPanel.SendCtrlChord(0x56))TraceSelection(" paste-sent");else TraceSelection(" paste-injection-failed");}else TraceSelection(" paste-focus");
            await Task.Delay(400);
        }catch(Exception ex){TraceSelection(" error:"+ex.GetType().Name);status.Text=Ui.ReplaceError+ex.Message;}
        finally{try{uint last=GetClipboardSequenceNumber();if(own!=0&&last==own||own==0&&copied!=0&&last==copied){if(original!=null)Clipboard.SetDataObject(original,true);else Clipboard.Clear();}}catch{}busy=false;}
    }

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
        if(flat.Length<8) throw new FormatException(Ui.NeedByte);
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
          ? Ui.RecoveryBits.Format(corrected,discarded,incomplete,replacements)
          : "";
        return decoded;
    }
    void ShowDecoded() {
        try{
            string warning;int chosen=((RadixChoice)decodeRadix.SelectedItem).Value;result.Text=chosen==0?AutoRadix.Decode(raw.Text,CurrentRadix,encoding.SelectedIndex==0,out warning):NumericCodec.Decode(raw.Text,chosen,encoding.SelectedIndex==0,out warning);
            status.Text=warning.Length==0 ? Ui.Ready : warning;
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
                if(!p.WaitForExit(30000)){try{p.Kill();}catch{}throw new Exception(Ui.OcrTimeout);}
                string output=outTask.GetAwaiter().GetResult();string errors=errTask.GetAwaiter().GetResult();
                if(p.ExitCode!=0&&errors.Contains("Windows OCR language not installed"))throw new Exception(Ui.NoOcrLanguage);
                if(p.ExitCode!=0) throw new Exception(Ui.OcrError+(errors.Length>240?errors.Substring(0,240):errors));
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
                if(selection.ShowDialog()!=DialogResult.OK){status.Text=Ui.AreaCancel;return;}
                area=selection.Selected;
            }
            await Task.Delay(250);
            if(area.Width>16000||area.Height>16000||(long)area.Width*area.Height>50000000)throw new Exception(Ui.AreaLarge);
            using(var bmp=new Bitmap(area.Width,area.Height,PixelFormat.Format32bppArgb)) {
                using(var g=Graphics.FromImage(bmp)) g.CopyFromScreen(area.Location,Point.Empty,area.Size);
                prefs.Compact=false;ApplyCompact();ShowWidget();status.Text=Ui.Scanning;
                raw.Text=await Task.Run(()=>Ocr(bmp));
                ShowDecoded();
            }
        }catch(Exception e){status.Text=e.Message;result.Clear();}
        finally{busy=false;capture.Enabled=true;decode.Enabled=true;if(!IsDisposed){ShowWidget();}}
    }
}
sealed class WidgetPrefs {
    public string Language="en";
    public int OpacityPercent=100,ScalePercent=100,AccentIndex=0,InputKey=12,CaptureKey=11,ReplaceKey=10,Radix=2,X=int.MinValue,Y=int.MinValue; public int InputMods=6,CaptureMods=6,ReplaceMods=6,InputVk=0x7B,CaptureVk=0x7A,ReplaceVk=0x79;
    public bool TopMost=false,Compact=false,MinimizeTray=true,CloseTray=false,Startup=false,StartHidden=true,RadialMenu=true;
    static string FileName{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BinaryTools","widget-settings.txt");}}
    const string RunKey="HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Run";
    const string RunName="BinaryToolsWidget";
    public WidgetPrefs Copy(){return (WidgetPrefs)MemberwiseClone();}
    public static Color Accent(int i){return new[]{Color.FromArgb(78,217,158),Color.FromArgb(104,170,255),Color.FromArgb(184,134,255),Color.FromArgb(255,167,98),Color.FromArgb(255,120,151)}[Math.Max(0,Math.Min(4,i))];}
    public static WidgetPrefs Load(){return Load(FileName);}
    internal static WidgetPrefs Load(string file){var p=new WidgetPrefs();bool prior=false;try{
        if(File.Exists(file))foreach(string line in File.ReadAllLines(file)){int at=line.IndexOf('=');if(at<=0)continue;string key=line.Substring(0,at);if(key=="InputVk")prior=true;string val=line.Substring(at+1);if(key=="Language"){p.Language=Ui.Normalize(val);continue;}var field=typeof(WidgetPrefs).GetField(key);if(field==null)continue;int n;bool b;if(field.FieldType==typeof(int)&&int.TryParse(val,out n))field.SetValue(p,n);else if(field.FieldType==typeof(bool)&&bool.TryParse(val,out b))field.SetValue(p,b);}
        if(!prior){p.InputVk=0x6F+p.InputKey;p.CaptureVk=0x6F+p.CaptureKey;p.ReplaceVk=0x6F+p.ReplaceKey;}p.Startup=Microsoft.Win32.Registry.GetValue(RunKey,RunName,null)!=null;
    }catch{}p.OpacityPercent=Math.Max(30,Math.Min(100,p.OpacityPercent));p.ScalePercent=Math.Max(80,Math.Min(120,p.ScalePercent));p.AccentIndex=Math.Max(0,Math.Min(4,p.AccentIndex));p.Radix=Math.Max(2,Math.Min(64,p.Radix));if(p.InputKey<1||p.InputKey>12||p.CaptureKey<1||p.CaptureKey>12||p.ReplaceKey<1||p.ReplaceKey>12||p.InputKey==p.CaptureKey||p.InputKey==p.ReplaceKey||p.CaptureKey==p.ReplaceKey){p.InputKey=12;p.CaptureKey=11;p.ReplaceKey=10;}if(!HotkeyText.Valid(p.InputMods,p.InputVk)||!HotkeyText.Valid(p.CaptureMods,p.CaptureVk)||!HotkeyText.Valid(p.ReplaceMods,p.ReplaceVk)){p.InputMods=p.CaptureMods=p.ReplaceMods=6;p.InputVk=0x7B;p.CaptureVk=0x7A;p.ReplaceVk=0x79;}return p;}
    public void Save(){Save(FileName);}
    internal void Save(string file){Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllLines(file,typeof(WidgetPrefs).GetFields().Where(f=>!f.IsStatic).Select(f=>f.Name+"="+f.GetValue(this)).ToArray());}
    public static void SetStartup(bool enabled){using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){if(key==null)throw new InvalidOperationException(Ui.StartupUnavailable);if(enabled)key.SetValue(RunName,"\""+Application.ExecutablePath+"\" --startup");else key.DeleteValue(RunName,false);}}
}
sealed class PixelTitle:Control {
    static readonly System.Collections.Generic.Dictionary<char,string[]> Glyphs=new System.Collections.Generic.Dictionary<char,string[]>{
        {'B',new[]{"11110","10001","10001","11110","10001","10001","11110"}},{'I',new[]{"111","010","010","010","010","010","111"}},{'N',new[]{"10001","11001","11001","10101","10011","10011","10001"}},{'A',new[]{"01110","10001","10001","11111","10001","10001","10001"}},{'R',new[]{"11110","10001","10001","11110","10100","10010","10001"}},{'Y',new[]{"10001","10001","01010","00100","00100","00100","00100"}},{'T',new[]{"11111","00100","00100","00100","00100","00100","00100"}},{'O',new[]{"01110","10001","10001","10001","10001","10001","01110"}},{'L',new[]{"10000","10000","10000","10000","10000","10000","11111"}},{'S',new[]{"01111","10000","10000","01110","00001","00001","11110"}}};
    public PixelTitle(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);BackColor=Theme.Background;}
    protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(BackColor);int unit=Math.Max(2,Math.Min(4,Height/9));int x=0,y=(Height-unit*7)/2;using(var b=new SolidBrush(Theme.Text))using(var a=new SolidBrush(Theme.Accent)){foreach(char c in "BINARY TOOLS"){if(c==' '){x+=unit*3;continue;}var g=Glyphs[c];for(int row=0;row<7;row++)for(int col=0;col<g[row].Length;col++)if(g[row][col]=='1')e.Graphics.FillRectangle(c=='T'||c=='O'?a:b,x+col*unit,y+row*unit,unit,unit);x+=(g[0].Length+1)*unit;}}}
}
static class HotkeyText {
    public static string Format(int mods,int vk){string s="";if((mods&2)!=0)s+="Ctrl+";if((mods&4)!=0)s+="Shift+";if((mods&1)!=0)s+="Alt+";if((mods&8)!=0)s+="Win+";string key=((Keys)vk).ToString();if(vk>=0x30&&vk<=0x39)key=((char)vk).ToString();return s+key;}
    public static bool Valid(int mods,int vk){return vk>0&&vk<256&&(mods!=0||vk>=0x70&&vk<=0x87)&&vk!=0x10&&vk!=0x11&&vk!=0x12&&vk!=0x5B&&vk!=0x5C;}
}
sealed class HotkeyBox:Control {
    public int Mods{get;private set;}public int Vk{get;private set;}bool listening;
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    public HotkeyBox(int mods,int vk){Mods=mods;Vk=vk;BackColor=Theme.Field;ForeColor=Theme.Text;Font=Theme.Font(10);Cursor=Cursors.Hand;TabStop=true;AccessibleRole=AccessibleRole.Text;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);}
    protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Parent==null?Theme.Card:Parent.BackColor);Shape.Paint(e.Graphics,new Rectangle(0,0,Width-1,Height-1),Theme.Field,listening?Theme.Accent:Theme.Border,6);TextRenderer.DrawText(e.Graphics,listening?Ui.PressKeys:HotkeyText.Format(Mods,Vk),Font,new Rectangle(8,0,Width-16,Height),listening?Theme.Accent:Theme.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);}
    protected override void OnClick(EventArgs e){base.OnClick(e);Focus();listening=true;Invalidate();}
    protected override void OnLostFocus(EventArgs e){listening=false;Invalidate();base.OnLostFocus(e);}
    protected override bool IsInputKey(Keys key){return true;}
    protected override void OnKeyDown(KeyEventArgs e){
        if(!listening){if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space){listening=true;Invalidate();e.SuppressKeyPress=true;}return;}
        if(e.KeyCode==Keys.Escape){listening=false;Invalidate();e.Handled=true;e.SuppressKeyPress=true;return;}
        int mods=(e.Control?2:0)|(e.Shift?4:0)|(e.Alt?1:0)|((GetAsyncKeyState(0x5B)<0||GetAsyncKeyState(0x5C)<0)?8:0);int key=(int)e.KeyCode;
        if(HotkeyText.Valid(mods,key)){Mods=mods;Vk=key;listening=false;Invalidate();}
        e.Handled=true;e.SuppressKeyPress=true;
    }
}
sealed class DarkSlider:Control {
    int current,min,max,dragLeft,dragWidth;public event EventHandler ValueChanged;
    public int Value{get{return current;}set{int n=Math.Max(min,Math.Min(max,value));if(current==n)return;current=n;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}}
    public DarkSlider(int value):this(value,30,100){}public DarkSlider(int value,int min,int max){this.min=min;this.max=max;current=Math.Max(min,Math.Min(max,value));BackColor=Theme.Background;ForeColor=Theme.Text;Font=Theme.Font(10,true);TabStop=true;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);}
    protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(BackColor);int x=7,w=Math.Max(10,Width-50),y=Height/2;int fill=(int)Math.Round(w*(current-min)/(double)(max-min));Shape.Paint(e.Graphics,new Rectangle(x,y-3,w,6),Theme.Border,Theme.Border,3);if(fill>1)Shape.Paint(e.Graphics,new Rectangle(x,y-3,fill,6),Theme.Accent,Theme.Accent,3);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(var b=new SolidBrush(Theme.Accent))e.Graphics.FillEllipse(b,x+fill-6,y-6,12,12);TextRenderer.DrawText(e.Graphics,current+"%",Font,new Rectangle(Width-42,0,42,Height),Theme.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.Right);}
    void FromScreen(int x){Value=min+(int)Math.Round((max-min)*Math.Max(0,Math.Min(1,(x-dragLeft)/(double)Math.Max(10,dragWidth))));}
    protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Focus();dragLeft=PointToScreen(new Point(7,0)).X;dragWidth=Math.Max(10,Width-50);Capture=true;FromScreen(PointToScreen(e.Location).X);}base.OnMouseDown(e);}
    protected override void OnMouseMove(MouseEventArgs e){if(Capture)FromScreen(Cursor.Position.X);base.OnMouseMove(e);}
    protected override void OnMouseUp(MouseEventArgs e){Capture=false;base.OnMouseUp(e);}
    protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||base.IsInputKey(k);}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Left)Value-=1;else if(e.KeyCode==Keys.Right)Value+=1;else base.OnKeyDown(e);}
}

static class RadialPixel {
    static readonly System.Collections.Generic.Dictionary<char,string[]> G=new System.Collections.Generic.Dictionary<char,string[]>{
        {'B',new[]{"11110","10001","10001","11110","10001","10001","11110"}},{'I',new[]{"111","010","010","010","010","010","111"}},{'N',new[]{"10001","11001","11001","10101","10011","10011","10001"}},
        {'O',new[]{"01110","10001","10001","10001","10001","10001","01110"}},{'C',new[]{"01111","10000","10000","10000","10000","10000","01111"}},{'T',new[]{"11111","00100","00100","00100","00100","00100","00100"}},
        {'D',new[]{"11110","10001","10001","10001","10001","10001","11110"}},{'E',new[]{"11111","10000","10000","11110","10000","10000","11111"}},{'H',new[]{"10001","10001","10001","11111","10001","10001","10001"}},
        {'X',new[]{"10001","10001","01010","00100","01010","10001","10001"}},{'A',new[]{"01110","10001","10001","11111","10001","10001","10001"}},{'S',new[]{"01111","10000","10000","01110","00001","00001","11110"}},
        {'L',new[]{"10000","10000","10000","10000","10000","10000","11111"}},{'R',new[]{"11110","10001","10001","11110","10100","10010","10001"}},
        {'0',new[]{"01110","10001","10001","10001","10001","10001","01110"}},{'1',new[]{"010","110","010","010","010","010","111"}},{'2',new[]{"01110","10001","00001","00010","00100","01000","11111"}},
        {'3',new[]{"11110","00001","00001","01110","00001","00001","11110"}},{'6',new[]{"01110","10000","10000","11110","10001","10001","01110"}},{'8',new[]{"01110","10001","10001","01110","10001","10001","01110"}}};
    public static void Draw(Graphics g,string text,int cx,int cy,int unit,Color color){g.SmoothingMode=SmoothingMode.None;int width=0;foreach(char c in text)width+=(c==' '?3:G.ContainsKey(c)?G[c][0].Length+1:0)*unit;width=Math.Max(0,width-unit);int x=cx-width/2,y=cy-unit*7/2;using(var b=new SolidBrush(color)){foreach(char c in text){if(c==' '){x+=unit*3;continue;}if(!G.ContainsKey(c))continue;var rows=G[c];for(int row=0;row<7;row++)for(int col=0;col<rows[row].Length;col++)if(rows[row][col]=='1')g.FillRectangle(b,x+col*unit,y+row*unit,unit,unit);x+=(rows[0].Length+1)*unit;}}}
}

sealed class RadialOverlay:Form {
    public static readonly int[] Bases={2,8,10,16,32};
    static readonly string[] Names={"BIN","OCT","DEC","HEX","BASE 32"};
    readonly Point origin;int selected=-1;readonly double[] anim=new double[5];readonly System.Windows.Forms.Timer timer;
    static double Normalize(double a){return (a%360+360)%360;}
    public static int Sector(Point start,Point current){int dx=current.X-start.X,dy=current.Y-start.Y;if(dx*dx+dy*dy<28*28)return -1;double angle=Math.Atan2(dy,dx)*180/Math.PI;return (int)(Normalize(angle+126)/72);}
    public RadialOverlay(Point p){origin=p;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;ClientSize=new Size(360,360);BackColor=Theme.Background;DoubleBuffered=true;Opacity=.97;
        Rectangle area=Screen.FromPoint(p).WorkingArea;Location=new Point(Math.Max(area.Left,Math.Min(area.Right-Width,p.X-Width/2)),Math.Max(area.Top,Math.Min(area.Bottom-Height,p.Y-Height/2)));
        using(var shape=new GraphicsPath()){shape.AddEllipse(ClientRectangle);Region=new Region(shape);}
        timer=new System.Windows.Forms.Timer{Interval=16};timer.Tick+=(s,e)=>{selected=Sector(origin,Cursor.Position);if(AdvanceAnimation())Invalidate();};timer.Start();}
    bool AdvanceAnimation(){bool changed=false;for(int i=0;i<anim.Length;i++){double target=i==selected?1:0;double before=anim[i];anim[i]+=(target-anim[i])*0.22;if(Math.Abs(anim[i]-target)<0.004)anim[i]=target;if(Math.Abs(anim[i]-before)>0.0001)changed=true;}return changed;}
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x08000000|0x80;return cp;}}
    public int Pick(Point p){int i=Sector(origin,p);return i<0?0:Bases[i];}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(Theme.Background);g.SmoothingMode=SmoothingMode.AntiAlias;
        for(int i=0;i<Bases.Length;i++){float start=-126+i*72;int r=153+(int)Math.Round(anim[i]*15);var box=new Rectangle(Width/2-r,Height/2-r,r*2,r*2);using(var brush=new SolidBrush(Theme.Blend(Theme.Card,Theme.Accent,anim[i])))g.FillPie(brush,box,start+1.5f,69f);}
        using(var brush=new SolidBrush(Theme.Background))g.FillEllipse(brush,Width/2-57,Height/2-57,114,114);using(var pen=new Pen(Theme.Border,1))g.DrawEllipse(pen,Width/2-57,Height/2-57,114,114);
        for(int i=0;i<Bases.Length;i++){double a=(-90+i*72)*Math.PI/180;double radius=108+anim[i]*8;int x=Width/2+(int)(radius*Math.Cos(a)),y=Height/2+(int)(radius*Math.Sin(a));var color=Theme.Blend(Theme.Text,Theme.Background,anim[i]);RadialPixel.Draw(g,Names[i],x,y-9,2,color);RadialPixel.Draw(g,Bases[i].ToString(),x,y+14,2,color);}
        RadialPixel.Draw(g,selected<0?"BASE":Names[selected],Width/2,Height/2-8,2,Theme.Accent);using(var small=Theme.Font(9))TextRenderer.DrawText(g,selected<0?Ui.Release:Ui.Select,small,new Rectangle(Width/2-55,Height/2+9,110,22),Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }

    protected override void Dispose(bool disposing){if(disposing&&timer!=null){timer.Stop();timer.Dispose();}base.Dispose(disposing);}
}
sealed class RadialGesture:IDisposable {
    const int WH_MOUSE_LL=14,WM_RBUTTONDOWN=0x204,WM_RBUTTONUP=0x205;
    delegate IntPtr MouseProc(int code,IntPtr w,IntPtr l);
    [StructLayout(LayoutKind.Sequential)]struct MouseInfo{public int x,y;public uint data,flags,time;public UIntPtr extra;}
    [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookEx(int id,MouseProc proc,IntPtr module,uint thread);
    [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr w,IntPtr l);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    readonly Control owner;readonly Func<bool> allowed;readonly Action<int> selected;readonly MouseProc proc;
    IntPtr hook;bool active;RadialOverlay overlay;
    public RadialGesture(Control owner,Func<bool> allowed,Action<int> selected){this.owner=owner;this.allowed=allowed;this.selected=selected;proc=Handle;hook=SetWindowsHookEx(WH_MOUSE_LL,proc,GetModuleHandle(null),0);}
    public bool Installed{get{return hook!=IntPtr.Zero;}}
    IntPtr Handle(int code,IntPtr w,IntPtr l){
        if(code<0)return CallNextHookEx(hook,code,w,l);
        int msg=w.ToInt32();
        if(msg==WM_RBUTTONDOWN&&!active&&allowed()&&GetAsyncKeyState(0x11)<0&&GetAsyncKeyState(0x10)<0){
            var data=(MouseInfo)Marshal.PtrToStructure(l,typeof(MouseInfo));var point=new Point(data.x,data.y);active=true;
            try{owner.BeginInvoke(new Action(()=>{if(active&&!owner.IsDisposed){if(overlay!=null)overlay.Dispose();overlay=new RadialOverlay(point);overlay.Show();}}));return new IntPtr(1);}catch{active=false;}
        }
        if(msg==WM_RBUTTONUP&&active){active=false;var data=(MouseInfo)Marshal.PtrToStructure(l,typeof(MouseInfo));var point=new Point(data.x,data.y);
            try{owner.BeginInvoke(new Action(()=>{if(overlay==null)return;int b=overlay.Pick(point);overlay.Close();overlay.Dispose();overlay=null;if(b>0)selected(b);}));}catch{}return new IntPtr(1);}
        return CallNextHookEx(hook,code,w,l);
    }
    public void Dispose(){active=false;if(hook!=IntPtr.Zero){UnhookWindowsHookEx(hook);hook=IntPtr.Zero;}if(overlay!=null){overlay.Close();overlay.Dispose();overlay=null;}}
}

sealed class DarkTrayRenderer:ToolStripProfessionalRenderer {
    public DarkTrayRenderer():base(new TrayColors()){RoundedEdges=true;}
    sealed class TrayColors:ProfessionalColorTable{
        public override Color ToolStripDropDownBackground{get{return Theme.Card;}}
        public override Color MenuBorder{get{return Theme.Border;}}
        public override Color MenuItemBorder{get{return Theme.Accent;}}
        public override Color MenuItemSelected{get{return Theme.Accent;}}
        public override Color MenuItemSelectedGradientBegin{get{return Theme.Accent;}}
        public override Color MenuItemSelectedGradientEnd{get{return Theme.Accent;}}
        public override Color ImageMarginGradientBegin{get{return Theme.Card;}}
        public override Color ImageMarginGradientMiddle{get{return Theme.Card;}}
        public override Color ImageMarginGradientEnd{get{return Theme.Card;}}
        public override Color SeparatorDark{get{return Theme.Border;}}
        public override Color SeparatorLight{get{return Theme.Card;}}
    }
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){if(e.Item.Selected){var r=new Rectangle(3,1,e.Item.Width-6,e.Item.Height-2);Shape.Paint(e.Graphics,r,Theme.Accent,Theme.Accent,4);}else{using(var b=new SolidBrush(Theme.Card))e.Graphics.FillRectangle(b,new Rectangle(Point.Empty,e.Item.Size));}}
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=e.Item.Selected?Theme.Background:Theme.Text;base.OnRenderItemText(e);}
}

sealed class SettingsDialog:Form {
    public WidgetPrefs Result;readonly DarkCombo accent;internal readonly DarkCombo language;readonly DarkSlider scale;readonly HotkeyBox input,capture,replace;readonly DarkSlider opacity;
    readonly System.Collections.Generic.Dictionary<RoundedButton,Func<bool>> toggles=new System.Collections.Generic.Dictionary<RoundedButton,Func<bool>>();
    [DllImport("user32.dll")]static extern bool ReleaseCapture();[DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
    RoundedButton Btn(object text,int x,int y,int w,int h,bool primary=false){var b=new RoundedButton{Text=text.ToString(),Tag=text as Caption,Location=new Point(x,y),Size=new Size(w,h)};Theme.StyleButton(b,primary);Controls.Add(b);return b;}
    DarkCombo Choose(object label,int x,int y,int w,object[] options,int selected){Controls.Add(Theme.Label(label,x,y,w,22,10,true,true));var c=Theme.Combo(x,y+24,w);c.Items.AddRange(options.Cast<object>());c.SelectedIndex=Math.Max(0,Math.Min(options.Length-1,selected));Controls.Add(c);return c;}
    void Toggle(object label,int y,Func<bool> get,Action<bool> set){Controls.Add(Theme.Label(label,20,y+7,356,28,10));var b=Btn(get()?Ui.On:Ui.Off,395,y,142,36,get());b.Tag=null;toggles[b]=get;b.Click+=(s,e)=>{set(!get());b.Text=get()?Ui.On:Ui.Off;Theme.StyleButton(b,get());b.Invalidate();};}
    readonly System.Collections.Generic.List<Control> appearanceOrder=new System.Collections.Generic.List<Control>();
    readonly System.Collections.Generic.Dictionary<Control,Rectangle> appearanceBounds=new System.Collections.Generic.Dictionary<Control,Rectangle>();
    readonly System.Collections.Generic.Dictionary<Control,float> appearanceFont=new System.Collections.Generic.Dictionary<Control,float>();
    int dialogScale=100;
    void RecordAppearance(Control parent){foreach(Control c in parent.Controls){appearanceOrder.Add(c);appearanceBounds[c]=c.Bounds;appearanceFont[c]=c.Font.Size;RecordAppearance(c);}}
    void ApplyDialogScale(int value){
        if(dialogScale==value)return;dialogScale=value;Point previous=Location;float ratio=value/100f;
        SuspendLayout();foreach(Control c in appearanceOrder)c.SuspendLayout();
        ClientSize=new Size(560*value/100,652*value/100);
        foreach(Control c in appearanceOrder){var r=appearanceBounds[c];c.Bounds=new Rectangle((int)Math.Round(r.X*ratio),(int)Math.Round(r.Y*ratio),(int)Math.Round(r.Width*ratio),(int)Math.Round(r.Height*ratio));c.Font=new Font(c.Font.FontFamily,Math.Max(7f,appearanceFont[c]*ratio),c.Font.Style);}
        foreach(Control c in appearanceOrder.AsEnumerable().Reverse())c.ResumeLayout(false);ResumeLayout(false);
        if(Visible){var area=Screen.FromPoint(previous).WorkingArea;Location=new Point(Math.Max(area.Left,Math.Min(area.Right-Width,previous.X)),Math.Max(area.Top,Math.Min(area.Bottom-Height,previous.Y)));}
        Shape.RoundControl(this,12);
    }
    void RefreshLanguage(string code){Ui.Set(code);Text=Ui.SettingsTitle;Ui.RefreshCaptions(this);language.AccessibleName=Ui.Language;foreach(var pair in toggles)pair.Key.Text=pair.Value()?Ui.On:Ui.Off;Invalidate(true);}
    public SettingsDialog(WidgetPrefs p):this(p,null,null){}
    public SettingsDialog(WidgetPrefs p,Action<int> liveOpacity,Action<int> liveScale){
        Result=p.Copy();Ui.Set(p.Language);Text=Ui.SettingsTitle;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(560,652);BackColor=Theme.Background;ForeColor=Theme.Text;Font=Theme.Font(10);Shape.RoundControl(this,12);
        var title=Theme.Label(Ui.WidgetSettings,20,15,271,36,19,true);Controls.Add(title);title.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);}};var close=Btn("×",512,12,30,32);close.Click+=(s,e)=>{DialogResult=DialogResult.Cancel;Close();};
        Controls.Add(Theme.Label(Ui.Language,285,22,76,24,10,true,true));
        language=Theme.Combo(360,16,140);language.Name="Language";language.Items.AddRange(new object[]{"English","Русский"});language.SelectedIndex=Ui.Normalize(p.Language)=="ru"?1:0;Controls.Add(language);
        language.SelectedIndexChanged+=(s,e)=>{Result.Language=language.SelectedIndex==1?"ru":"en";RefreshLanguage(Result.Language);};
        Controls.Add(Theme.Label(Ui.Opacity,20,68,164,22,10,true,true));opacity=new DarkSlider(p.OpacityPercent){Location=new Point(20,92),Size=new Size(164,31)};Controls.Add(opacity);opacity.ValueChanged+=(s,e)=>{Result.OpacityPercent=opacity.Value;Opacity=opacity.Value/100d;if(liveOpacity!=null)liveOpacity(opacity.Value);};
        Controls.Add(Theme.Label(Ui.Scale,197,68,164,22,10,true,true));scale=new DarkSlider(p.ScalePercent,80,120){Location=new Point(197,92),Size=new Size(164,31)};Controls.Add(scale);scale.ValueChanged+=(s,e)=>{Result.ScalePercent=scale.Value;ApplyDialogScale(scale.Value);if(liveScale!=null)liveScale(scale.Value);};
        accent=Choose(Ui.Accent,374,68,163,new[]{Ui.Mint,Ui.Blue,Ui.Purple,Ui.Orange,Ui.Pink},p.AccentIndex);
        Toggle(Ui.TopMost,140,()=>Result.TopMost,v=>Result.TopMost=v);
        Toggle(Ui.CompactMode,182,()=>Result.Compact,v=>Result.Compact=v);
        Toggle(Ui.MinTray,224,()=>Result.MinimizeTray,v=>Result.MinimizeTray=v);
        Toggle(Ui.CloseTray,266,()=>Result.CloseTray,v=>Result.CloseTray=v);
        Toggle(Ui.Startup,308,()=>Result.Startup,v=>Result.Startup=v);
        Toggle(Ui.StartHidden,350,()=>Result.StartHidden,v=>Result.StartHidden=v);
        Toggle(Ui.Wheel,392,()=>Result.RadialMenu,v=>Result.RadialMenu=v);
        Controls.Add(Theme.Label(Ui.ToggleInput,20,448,164,22,10,true,true));input=new HotkeyBox(p.InputMods,p.InputVk){Location=new Point(20,472),Size=new Size(164,31)};Controls.Add(input);
        Controls.Add(Theme.Label(Ui.CaptureCode,197,448,164,22,10,true,true));capture=new HotkeyBox(p.CaptureMods,p.CaptureVk){Location=new Point(197,472),Size=new Size(164,31)};Controls.Add(capture);
        Controls.Add(Theme.Label(Ui.EncodeSelection,374,448,163,22,10,true,true));replace=new HotkeyBox(p.ReplaceMods,p.ReplaceVk){Location=new Point(374,472),Size=new Size(163,31)};Controls.Add(replace);
        Controls.Add(Theme.Label(Ui.KeysHint,20,509,517,22,9,false,true));
        Controls.Add(Theme.Label(Ui.LocalSettings,20,535,517,35,9,false,true));
        var cancel=Btn(Ui.Cancel,20,588,130,40);cancel.Click+=(s,e)=>{DialogResult=DialogResult.Cancel;Close();};
        var reset=Btn(Ui.Reset,161,588,130,40);reset.Click+=(s,e)=>{var defaults=new WidgetPrefs{Radix=p.Radix,X=p.X,Y=p.Y};Result=defaults;DialogResult=DialogResult.OK;Close();};
        var save=Btn(Ui.Save,302,588,235,40,true);save.Click+=(s,e)=>{if(input.Vk==capture.Vk&&input.Mods==capture.Mods||input.Vk==replace.Vk&&input.Mods==replace.Mods||capture.Vk==replace.Vk&&capture.Mods==replace.Mods){MessageBox.Show(Ui.KeyConflict);return;}Result.OpacityPercent=opacity.Value;Result.ScalePercent=scale.Value;Result.AccentIndex=accent.SelectedIndex;Result.InputVk=input.Vk;Result.InputMods=input.Mods;Result.CaptureVk=capture.Vk;Result.CaptureMods=capture.Mods;Result.ReplaceVk=replace.Vk;Result.ReplaceMods=replace.Mods;DialogResult=DialogResult.OK;Close();};
        RefreshLanguage(p.Language);RecordAppearance(this);Opacity=p.OpacityPercent/100d;ApplyDialogScale(p.ScalePercent);
    }
}

static class Theme {
    public static readonly Color Background=Color.FromArgb(8,10,14), Card=Color.FromArgb(17,21,28), Field=Color.FromArgb(11,14,19), Border=Color.FromArgb(41,50,61), Text=Color.FromArgb(231,239,246), Muted=Color.FromArgb(149,163,177);
    public static Color Accent=Color.FromArgb(78,217,158);
    public static Font Font(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular);}
    public static Label Label(object text,int x,int y,int width,int height,float size=10,bool bold=false,bool muted=false){return new Label{Text=text.ToString(),Tag=text as Caption,Location=new Point(x,y),Size=new Size(width,height),Font=Font(size,bold),ForeColor=muted?Muted:Text,BackColor=Color.Transparent};}
    public static Color Blend(Color a,Color b,double t){return Color.FromArgb((int)Math.Round(a.R+(b.R-a.R)*t),(int)Math.Round(a.G+(b.G-a.G)*t),(int)Math.Round(a.B+(b.B-a.B)*t));}
    public static void StyleButton(Button b,bool primary){
        b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=primary?0:1;b.FlatAppearance.BorderColor=Border;
        b.BackColor=primary?Accent:Color.FromArgb(25,32,40);b.ForeColor=primary?Background:Text;
        b.Font=Font(10,true);b.Cursor=Cursors.Hand;b.FlatAppearance.MouseOverBackColor=primary?Blend(Accent,Color.White,0.18):Color.FromArgb(41,51,62);
        b.FlatAppearance.MouseDownBackColor=primary?Blend(Accent,Background,0.22):Color.FromArgb(52,64,77);
    }
    public static DarkCombo Combo(int x,int y,int w){return new DarkCombo{Location=new Point(x,y),Size=new Size(w,31)};}
}
static class AutoRadix {
    sealed class Candidate {public int Base;public string Text;public double Score;}
    const string Digits="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz+/";
    public static string Name(int radix){return radix==2?"BIN (2)":radix==8?"OCT (8)":radix==10?"DEC (10)":radix==16?"HEX (16)":"BASE "+radix;}
    static int Parse(string s,int radix){int v=0;foreach(char c in s){int d=Digits.IndexOf(radix<=36?Char.ToUpperInvariant(c):c);if(d<0||d>=radix)return -1;v=v*radix+d;if(v>255)return -1;}return v;}
    static bool TryDecode(string[] tokens,int radix,bool utf8,out string decoded,out double grouping) {
        decoded=null;grouping=0;if(tokens.Length==0)return false;
        int width=NumericCodec.Width(radix);string flat=String.Concat(tokens);
        var bytes=new System.Collections.Generic.List<byte>();bool fixedGroups=flat.Length%width==0;
        if(fixedGroups)for(int i=0;i<flat.Length;i+=width){int v=Parse(flat.Substring(i,width),radix);if(v<0){fixedGroups=false;break;}bytes.Add((byte)v);}
        if(fixedGroups){grouping=tokens.Length>1?(tokens.All(t=>t.Length%width==0)?2.5:1.1):1.0;}
        else{
            bytes.Clear();foreach(string token in tokens){
                if(token.Length<=width){int v=Parse(token,radix);if(v<0)return false;bytes.Add((byte)v);}
                else if(token.Length%width==0){for(int i=0;i<token.Length;i+=width){int v=Parse(token.Substring(i,width),radix);if(v<0)return false;bytes.Add((byte)v);}}
                else return false;
            }grouping=tokens.Length>1?0.3:-0.7;
        }
        try{decoded=(utf8?(Encoding)new UTF8Encoding(false,true):Encoding.GetEncoding(1251)).GetString(bytes.ToArray());return decoded.Length>0;}
        catch(DecoderFallbackException){return false;}
    }
    static double TextScore(string s){
        double score=0;int letters=0,space=0,words=0,regular=0,vowels=0;
        foreach(char c in s){
            if(Char.IsControl(c)&&c!='\n'&&c!='\r'&&c!='\t'){score-=10;continue;}
            if(c=='\uFFFD'){score-=10;continue;}
            if(Char.IsLetter(c)){letters++;bool common=c>='A'&&c<='Z'||c>='a'&&c<='z'||c>='А'&&c<='я'||c=='ё'||c=='Ё';score+=common?3:1;if(common)regular++;if("AEIOUYaeiouyАЕЁИОУЫЭЮЯаеёиоуыэюя".IndexOf(c)>=0)vowels++;}
            else if(Char.IsWhiteSpace(c)){score+=2;space++;}
            else if(Char.IsDigit(c))score+=1.3;
            else if(".,!?-—:;()[]'\"/@&_+".IndexOf(c)>=0)score+=0.7;
            else score-=1.2;
        }
        foreach(string w in System.Text.RegularExpressions.Regex.Split(s,@"\s+"))if(w.Length>=2&&w.Any(Char.IsLetter))words++;
        double value=score/Math.Max(1,s.Length);
        if(letters>=4&&regular>0){double ratio=vowels/(double)regular;if(ratio>=0.18&&ratio<=0.80)value+=0.5;else value-=0.5;}
        if(words>=2&&space>0)value+=0.45;
        if(s.Length>=3&&letters/(double)s.Length>.65)value+=0.4;
        return value;
    }
    static string DecodeSingle(string code,int preferred,bool utf8,out string warning,out int detected,out bool uncertain){detected=preferred;uncertain=false;
        var trimmed=code.Trim();if(trimmed.Length==0)throw new FormatException(Ui.Empty);
        int forced=0;
        string[] prefixes={"0b","0o","0d","0x"};int[] bases={2,8,10,16};
        for(int i=0;i<prefixes.Length;i++)if(trimmed.StartsWith(prefixes[i],StringComparison.OrdinalIgnoreCase)){
            forced=bases[i];trimmed=System.Text.RegularExpressions.Regex.Replace(trimmed,@"(?i)(?<![0-9A-Z])"+prefixes[i],"");break;
        }
        if(forced>0){detected=forced;string w;string txt=NumericCodec.Decode(trimmed,forced,utf8,out w);warning=Ui.Prefix+Name(forced)+(w.Length>0?". "+w:"");return txt;}
        var tokens=System.Text.RegularExpressions.Regex.Matches(trimmed,@"[0-9A-Za-z+/]+").Cast<System.Text.RegularExpressions.Match>().Select(m=>m.Value).ToArray();
        var candidates=new System.Collections.Generic.List<Candidate>();string flat=String.Concat(tokens);
        bool binary=flat.Length>=8&&flat.All(c=>c=='0'||c=='1');
        for(int b=2;b<=64;b++){
            string text;double g;if(!TryDecode(tokens,b,utf8,out text,out g))continue;
            double score=TextScore(text)+g+(b==preferred?0.2:0)+(b==2||b==8||b==10||b==16?0.75:0);
            if(binary&&b==2)score+=4.5; if(b==16&&tokens.Length>1&&tokens.All(t=>t.Length==2))score+=0.65;
            candidates.Add(new Candidate{Base=b,Text=text,Score=score});
        }
        if(candidates.Count==0){uncertain=true;
            string w;string text=NumericCodec.Decode(code,preferred,utf8,out w);warning=Ui.Unknown+Name(preferred)+". "+w;return text;
        }
        var ranked=candidates.OrderByDescending(c=>c.Score).ThenBy(c=>c.Base).ToList();var best=ranked[0];detected=best.Base;
        var close=ranked.Where(c=>c.Base!=best.Base&&c.Score>=best.Score-1.0).OrderByDescending(c=>c.Base==2||c.Base==8||c.Base==10||c.Base==16).ThenByDescending(c=>c.Score).Take(4).Select(c=>Name(c.Base)).ToArray();
        warning=Ui.Auto+Name(best.Base);
        uncertain=close.Length>0||best.Text.Length<=2&&ranked.Count>1;
        if(uncertain)warning+=Ui.Possible+String.Join(", ",close.Length>0?close:ranked.Skip(1).Take(3).Select(c=>Name(c.Base)).ToArray())+Ui.PickManual;
        else warning+=Ui.Likely;
        return best.Text;
    }
    sealed class Piece {public bool Uncertain;public int Base;public string Text,Warning;}
    static Piece ReadPiece(string code,int preferred,bool utf8){int b;string w;bool uncertain;string text=DecodeSingle(code,preferred,utf8,out w,out b,out uncertain);return new Piece{Base=b,Text=text,Warning=w,Uncertain=uncertain};}
    static string JoinPieces(System.Collections.Generic.List<Piece> pieces,string separator,out string warning,bool explicitMarkers){
        string sequence=String.Join(" → ",pieces.Select(p=>Name(p.Base)).ToArray());
        bool uncertain=pieces.Any(p=>p.Uncertain||p.Text.IndexOf('\uFFFD')>=0);
        warning=(explicitMarkers?Ui.MixedLabels:Ui.MixedAuto)+sequence+(uncertain?Ui.AmbiguousParts:Ui.VerifyBases);
        return String.Join(separator,pieces.Select(p=>p.Text).ToArray());
    }
    static int MarkerBase(string marker){
        string m=marker.ToUpperInvariant().Replace(" ","").Replace("\t","").TrimEnd(':');
        if(m=="0B"||m=="BIN")return 2;if(m=="0O"||m=="OCT")return 8;if(m=="0D"||m=="DEC")return 10;if(m=="0X"||m=="HEX")return 16;
        int b;if(m.StartsWith("BASE")&&int.TryParse(m.Substring(4),out b)&&b>=2&&b<=64)return b;return 0;
    }
    static bool TryMarked(string code,int preferred,bool utf8,out string text,out string warning){
        text=null;warning=null;
        var matches=System.Text.RegularExpressions.Regex.Matches(code,@"(?i)(?<![0-9A-Za-z+/])(?:BIN\s*:|OCT\s*:|DEC\s*:|HEX\s*:|BASE\s*\d{1,2}\s*:|0[bodx](?=\s*[0-9A-F]))");
        if(matches.Count==0)return false;
        var segments=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<int,string>>();
        if(matches[0].Index>0){string before=code.Substring(0,matches[0].Index).Trim(' ','\r','\n','\t',';','|');if(before.Length>0)segments.Add(new System.Collections.Generic.KeyValuePair<int,string>(0,before));}
        for(int i=0;i<matches.Count;i++){var m=matches[i];int b=MarkerBase(m.Value);if(b==0)return false;int end=i+1<matches.Count?matches[i+1].Index:code.Length;string data=code.Substring(m.Index+m.Length,end-m.Index-m.Length).Trim(' ','\r','\n','\t',';','|');if(data.Length==0)return false;
            if(segments.Count>0&&segments[segments.Count-1].Key==b){var last=segments[segments.Count-1];segments[segments.Count-1]=new System.Collections.Generic.KeyValuePair<int,string>(b,last.Value+" "+data);}
            else segments.Add(new System.Collections.Generic.KeyValuePair<int,string>(b,data));
        }
        if(segments.Count==1&&segments[0].Key!=0){int b=segments[0].Key;string w;text=NumericCodec.Decode(segments[0].Value,b,utf8,out w);warning=Ui.Explicit+Name(b)+(w.Length>0?". "+w:"");return true;}
        var pieces=new System.Collections.Generic.List<Piece>();
        foreach(var part in segments){if(part.Key==0)pieces.Add(ReadPiece(part.Value,preferred,utf8));else{string w;string decoded=NumericCodec.Decode(part.Value,part.Key,utf8,out w);pieces.Add(new Piece{Base=part.Key,Text=decoded,Warning=w});}}
        text=JoinPieces(pieces,"",out warning,true);return true;
    }
    static bool ReadSeparate(string[] parts,int preferred,bool utf8,out System.Collections.Generic.List<Piece> pieces){
        pieces=new System.Collections.Generic.List<Piece>();try{foreach(string part in parts){if(String.IsNullOrWhiteSpace(part))continue;var p=ReadPiece(part,preferred,utf8);if(p.Text.Length==0||p.Text.Any(c=>Char.IsControl(c)&&c!='\t'&&c!='\n'&&c!='\r')||p.Text.IndexOf('\uFFFD')>=0)return false;pieces.Add(p);}return pieces.Count>=2&&pieces.Select(p=>p.Base).Distinct().Count()>1;}catch(FormatException){return false;}
    }
    static int ShapeOf(string t){if(t.Length>=8&&t.Length%8==0&&t.All(c=>c=='0'||c=='1'))return 8;if(t.Length==3&&t.All(Char.IsDigit))return 3;if(t.Length==2)return 2;return 0;}
    static bool TryShapeRuns(string code,int preferred,bool utf8,out System.Collections.Generic.List<Piece> pieces){
        pieces=null;var tokens=System.Text.RegularExpressions.Regex.Matches(code,@"[0-9A-Za-z+/]+").Cast<System.Text.RegularExpressions.Match>().Select(m=>m.Value).ToArray();
        if(tokens.Length<2)return false;bool hasBinary=tokens.Any(t=>ShapeOf(t)==8);var runs=new System.Collections.Generic.List<string>();var current=new System.Collections.Generic.List<string>();int last=-1;
        foreach(string t in tokens){int shape=ShapeOf(t);if(shape==0)return false;if(last!=-1&&shape!=last){if(current.Count<2&&!hasBinary)return false;runs.Add(String.Join(" ",current.ToArray()));current.Clear();}current.Add(t);last=shape;}
        if(current.Count<2&&!hasBinary)return false;runs.Add(String.Join(" ",current.ToArray()));if(runs.Count<2||runs.Count>16)return false;
        return ReadSeparate(runs.ToArray(),preferred,utf8,out pieces);
    }
    public static string Decode(string code,int preferred,bool utf8,out string warning){
        if(String.IsNullOrWhiteSpace(code))throw new FormatException(Ui.Empty);
        string marked;if(TryMarked(code,preferred,utf8,out marked,out warning))return marked;
        Piece single=null;FormatException failure=null;try{single=ReadPiece(code,preferred,utf8);}catch(FormatException ex){failure=ex;}double baseline=single==null?-1000:TextScore(single.Text);
        var lines=System.Text.RegularExpressions.Regex.Split(code,@"\r?\n|\s+[|;]\s+");
        System.Collections.Generic.List<Piece> pieces;
        if(lines.Length>1&&ReadSeparate(lines,preferred,utf8,out pieces)){
            string candidate=String.Join("\r\n",pieces.Select(p=>p.Text).ToArray());
            if(TextScore(candidate)>=baseline-0.1)return JoinPieces(pieces,"\r\n",out warning,false);
        }
        if(TryShapeRuns(code,preferred,utf8,out pieces)){
            string candidate=String.Concat(pieces.Select(p=>p.Text).ToArray());
            if(TextScore(candidate)>=baseline-0.05)return JoinPieces(pieces,"",out warning,false);
        }
        if(single==null)throw failure;warning=single.Warning;return single.Text;
    }

}

static class Shape {
    public static GraphicsPath Rounded(Rectangle r,int radius) {
        var p=new GraphicsPath();int d=Math.Max(2,Math.Min(radius*2,Math.Min(r.Width,r.Height)));
        p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
    public static void Paint(Graphics g,Rectangle r,Color fill,Color outline,int radius=6) {
        if(r.Width<2||r.Height<2)return;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Rounded(r,radius))using(var b=new SolidBrush(fill))using(var p=new Pen(outline)){g.FillPath(b,path);g.DrawPath(p,path);}
    }
    public static void RoundControl(Control c,int radius=7) {
        if(c.Width<2||c.Height<2)return;using(var p=Rounded(new Rectangle(0,0,c.Width,c.Height),radius)){var old=c.Region;c.Region=new Region(p);if(old!=null)old.Dispose();}
    }
}
sealed class RoundedPanel:Panel {
    public RoundedPanel(){DoubleBuffered=true;Resize+=(s,e)=>Shape.RoundControl(this,8);}
}
sealed class RoundedButton:Button {
    bool hover,pressed;
    public RoundedButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);Resize+=(s,e)=>Shape.RoundControl(this,6);}
    protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hover=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(Parent==null?Theme.Card:Parent.BackColor);
        Color fill=!Enabled?Theme.Border:pressed?FlatAppearance.MouseDownBackColor:hover?FlatAppearance.MouseOverBackColor:BackColor;
        Shape.Paint(e.Graphics,new Rectangle(0,0,Width-1,Height-1),fill,Focused?Theme.Accent:FlatAppearance.BorderSize>0?Theme.Border:fill,6);
        TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,Enabled?ForeColor:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
    }
}
sealed class DarkScroll:Control {
    int value,maximum,page=1,grab;bool dragging;public event EventHandler ValueChanged;
    public DarkScroll(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);BackColor=Theme.Field;Cursor=Cursors.Hand;TabStop=false;}
    public int Value{get{return value;}}
    public void UpdateRange(int current,int max,int visible){maximum=Math.Max(0,max);page=Math.Max(1,visible);value=Math.Max(0,Math.Min(maximum,current));Invalidate();}
    Rectangle Thumb(){int h=Math.Max(16,(int)((Height-4)*(double)page/(page+maximum)));h=Math.Min(Height-4,h);int travel=Math.Max(0,Height-4-h);return new Rectangle(2,2+(maximum==0?0:(int)(travel*(double)value/maximum)),Math.Max(2,Width-4),Math.Max(2,h));}
    protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(BackColor);if(Height>5&&maximum>0)Shape.Paint(e.Graphics,new Rectangle(2,2,Math.Max(2,Width-4),Math.Max(2,Height-4)),Color.FromArgb(23,29,37),Color.FromArgb(23,29,37),4);if(maximum>0){var t=Thumb();Shape.Paint(e.Graphics,t,dragging?Theme.Accent:Color.FromArgb(76,91,105),dragging?Theme.Accent:Color.FromArgb(76,91,105),4);}}
    void Change(int v){int next=Math.Max(0,Math.Min(maximum,v));if(next==value)return;value=next;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left||maximum==0)return;var t=Thumb();if(t.Contains(e.Location)){dragging=true;grab=e.Y-t.Y;Capture=true;Invalidate();}else Change(value+(e.Y<t.Y?-page:page));}
    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(!dragging)return;var t=Thumb();int travel=Math.Max(1,Height-4-t.Height);Change((int)Math.Round((e.Y-2-grab)*maximum/(double)travel));}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=false;Capture=false;Invalidate();}
    protected override void OnMouseWheel(MouseEventArgs e){Change(value-(e.Delta/120)*3);base.OnMouseWheel(e);}
}
sealed class DarkList:Control {
    readonly System.Collections.Generic.List<object> items;readonly DarkScroll scroll;readonly Action<int> select;readonly Action close;int top,hover=-1,selected;
    const int Row=30;
    public DarkList(System.Collections.Generic.List<object> values,int current,int width,Action<int> selectItem,Action closeList){
        items=values;selected=Math.Max(0,current);select=selectItem;close=closeList;
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);TabStop=true;BackColor=Theme.Field;Font=Theme.Font(10);
        Size=new Size(width,Math.Min(9,items.Count)*Row+8);scroll=new DarkScroll{Location=new Point(Width-14,4),Size=new Size(12,Height-8),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Right};
        scroll.ValueChanged+=(s,e)=>{top=scroll.Value;Invalidate();};Controls.Add(scroll);
        top=Math.Max(0,Math.Min(selected,Math.Max(0,items.Count-VisibleRows)));RefreshScroll();
    }
    public void ResetSelected(int current){MoveSelection(Math.Max(0,current));}
    int VisibleRows{get{return Math.Max(1,(Height-8)/Row);}}
    void RefreshScroll(){scroll.UpdateRange(top,Math.Max(0,items.Count-VisibleRows),VisibleRows);}
    void MoveSelection(int i){selected=Math.Max(0,Math.Min(items.Count-1,i));if(selected<top)top=selected;if(selected>=top+VisibleRows)top=selected-VisibleRows+1;RefreshScroll();Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(Theme.Field);Shape.Paint(e.Graphics,new Rectangle(0,0,Width-1,Height-1),Theme.Field,Theme.Border,6);
        for(int i=0;i<VisibleRows&&i+top<items.Count;i++){int id=i+top;var r=new Rectangle(5,4+i*Row,Width-23,Row-2);
            if(id==selected||id==hover)Shape.Paint(e.Graphics,r,id==selected?Color.FromArgb(29,57,48):Color.FromArgb(26,34,43),id==selected?Color.FromArgb(29,57,48):Color.FromArgb(26,34,43),4);
            TextRenderer.DrawText(e.Graphics,items[id].ToString(),Font,new Rectangle(r.X+8,r.Y,r.Width-10,r.Height),id==selected?Theme.Accent:Theme.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);}
    }
    protected override void OnMouseMove(MouseEventArgs e){hover=e.X<Width-15&&e.Y>=4?top+(e.Y-4)/Row:-1;Invalidate();base.OnMouseMove(e);}
    protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);int i=top+(e.Y-4)/Row;if(e.Button==MouseButtons.Left&&e.X<Width-15&&e.Y>=4&&i>=0&&i<items.Count)select(i);}
    protected override void OnMouseWheel(MouseEventArgs e){top=Math.Max(0,Math.Min(Math.Max(0,items.Count-VisibleRows),top-(e.Delta/120)*3));RefreshScroll();Invalidate();base.OnMouseWheel(e);}
    protected override bool IsInputKey(Keys k){return k==Keys.Up||k==Keys.Down||k==Keys.PageUp||k==Keys.PageDown||k==Keys.Enter||k==Keys.Escape||base.IsInputKey(k);}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Up)MoveSelection(selected-1);else if(e.KeyCode==Keys.Down)MoveSelection(selected+1);else if(e.KeyCode==Keys.PageUp)MoveSelection(selected-VisibleRows);else if(e.KeyCode==Keys.PageDown)MoveSelection(selected+VisibleRows);else if(e.KeyCode==Keys.Enter)select(selected);else if(e.KeyCode==Keys.Escape)close();else{base.OnKeyDown(e);return;}e.Handled=true;e.SuppressKeyPress=true;}
}
sealed class DarkCombo:Control {
    public readonly System.Collections.Generic.List<object> Items=new System.Collections.Generic.List<object>();int selected=-1;bool hover;bool suppressClick;System.Windows.Forms.Timer clickReleaseTimer;ToolStripDropDown popup;DarkList dropList;public event EventHandler SelectedIndexChanged;
    public DarkCombo(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);BackColor=Theme.Field;ForeColor=Theme.Text;Font=Theme.Font(10);TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.ComboBox;}
    public int SelectedIndex{get{return selected;}set{if(value< -1||value>=Items.Count||selected==value)return;selected=value;Invalidate();if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);}}
    public object SelectedItem{get{return selected>=0&&selected<Items.Count?Items[selected]:null;}}
    protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Parent==null?Theme.Card:Parent.BackColor);Shape.Paint(e.Graphics,new Rectangle(0,0,Width-1,Height-1),hover?Color.FromArgb(19,25,33):Theme.Field,Focused?Theme.Accent:Theme.Border,6);TextRenderer.DrawText(e.Graphics,SelectedItem==null?"":SelectedItem.ToString(),Font,new Rectangle(12,0,Width-39,Height),Theme.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(var p=new Pen(Theme.Muted,1.6f)){int x=Width-17,y=Height/2;e.Graphics.DrawLines(p,new Point[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)});}}
    protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
    protected override void OnClick(EventArgs e){base.OnClick(e);Focus();if(suppressClick){ClearClickSuppression();return;}Open();}
    protected override bool IsInputKey(Keys key){return key==Keys.Up||key==Keys.Down||key==Keys.Enter||key==Keys.Space||base.IsInputKey(key);}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Down&&selected+1<Items.Count)SelectedIndex=selected+1;else if(e.KeyCode==Keys.Up&&selected>0)SelectedIndex=selected-1;else if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space)Open();else{base.OnKeyDown(e);return;}e.Handled=true;e.SuppressKeyPress=true;}
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    void ClearClickSuppression(){suppressClick=false;if(clickReleaseTimer!=null)clickReleaseTimer.Stop();}
    void SuppressClosingClick(){
        suppressClick=true;
        if(clickReleaseTimer==null){clickReleaseTimer=new System.Windows.Forms.Timer{Interval=10};clickReleaseTimer.Tick+=(s,e)=>{if(GetAsyncKeyState(1)>=0)ClearClickSuppression();};}
        clickReleaseTimer.Start();
    }
    void Open(){
        if(Items.Count==0||IsDisposed)return;
        if(popup!=null&&!popup.IsDisposed&&popup.Visible){popup.Close();return;}
        if(popup!=null&&!popup.IsDisposed&&dropList!=null&&dropList.Width!=Width){popup.Dispose();popup=null;}if(popup==null||popup.IsDisposed){
            var menu=new ToolStripDropDown{AutoSize=false,Padding=new Padding(0),Margin=new Padding(0),BackColor=Theme.Field,DropShadowEnabled=true};popup=menu;
            dropList=new DarkList(Items,selected,Width,i=>{SelectedIndex=i;if(!menu.IsDisposed&&menu.Visible)menu.Close();},()=>{if(!menu.IsDisposed&&menu.Visible)menu.Close();});
            var host=new ToolStripControlHost(dropList){AutoSize=false,Size=dropList.Size,Margin=new Padding(0),Padding=new Padding(0)};menu.Items.Add(host);menu.Size=dropList.Size;
            menu.Closed+=(s,e)=>{if(!IsDisposed){if(e.CloseReason==ToolStripDropDownCloseReason.AppClicked&&ClientRectangle.Contains(PointToClient(Cursor.Position)))SuppressClosingClick();Invalidate();}};
        }
        dropList.Font=Font;dropList.ResetSelected(selected);
        popup.Show(this,new Point(0,Height+3));
        if(popup!=null&&!popup.IsDisposed&&popup.Visible&&!dropList.IsDisposed)dropList.Focus();
        Invalidate();
    }
    protected override void Dispose(bool disposing){
        if(disposing&&clickReleaseTimer!=null){clickReleaseTimer.Stop();clickReleaseTimer.Dispose();clickReleaseTimer=null;}if(disposing&&popup!=null){var old=popup;popup=null;if(!old.IsDisposed){if(old.Visible)old.Close();old.Dispose();}}
        base.Dispose(disposing);
    }

}
sealed class InnerEdit:TextBox {
    public Action<int> ScrollWheel; protected override void WndProc(ref Message m){if(m.Msg==0x20A&&ScrollWheel!=null){ScrollWheel(unchecked((short)(m.WParam.ToInt64()>>16)));return;}base.WndProc(ref m);}
}
sealed class DarkTextBox:UserControl {
    readonly InnerEdit edit;readonly DarkScroll scroll;readonly bool multiline;bool updating;public event EventHandler Submitted;
    [DllImport("user32.dll",CharSet=CharSet.Auto)]static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
    public DarkTextBox(bool multiline,bool readOnly){
        this.multiline=multiline;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);BackColor=Theme.Field;ForeColor=Theme.Text;TabStop=false;
        edit=new InnerEdit{Multiline=multiline,ReadOnly=readOnly,ScrollBars=ScrollBars.None,BorderStyle=BorderStyle.None,BackColor=Theme.Field,ForeColor=Theme.Text,Font=new Font("Consolas",12),WordWrap=true};
        scroll=new DarkScroll{Visible=multiline,BackColor=Theme.Field};Controls.Add(edit);Controls.Add(scroll);
        edit.TextChanged+=(s,e)=>{OnTextChanged(e);UpdateScroll();};edit.KeyDown+=(s,e)=>{if(!multiline&&e.KeyCode==Keys.Enter){e.Handled=true;e.SuppressKeyPress=true;if(Submitted!=null)Submitted(this,EventArgs.Empty);}};edit.KeyUp+=(s,e)=>UpdateScroll();edit.MouseUp+=(s,e)=>UpdateScroll();edit.GotFocus+=(s,e)=>Invalidate();edit.LostFocus+=(s,e)=>Invalidate();
        edit.ScrollWheel=delta=>{ScrollTo(FirstLine()-(delta/120)*3);};scroll.ValueChanged+=(s,e)=>ScrollTo(scroll.Value);
        Resize+=(s,e)=>{LayoutParts();UpdateScroll();};LayoutParts();
    }
    void LayoutParts(){if(edit==null)return;edit.Location=new Point(9,multiline?8:Math.Max(4,(Height-edit.Font.Height)/2));edit.Size=new Size(Math.Max(16,Width-(multiline?28:18)),Math.Max(16,multiline?Height-16:edit.Font.Height+2));scroll.Location=new Point(Math.Max(0,Width-15),6);scroll.Size=new Size(12,Math.Max(4,Height-12));}
    int FirstLine(){return edit.IsHandleCreated?(int)SendMessage(edit.Handle,0xCE,IntPtr.Zero,IntPtr.Zero):0;}
    void ScrollTo(int line){if(!edit.IsHandleCreated||updating||!multiline)return;int count=(int)SendMessage(edit.Handle,0xBA,IntPtr.Zero,IntPtr.Zero);int page=Math.Max(1,edit.ClientSize.Height/edit.Font.Height);int desired=Math.Max(0,Math.Min(Math.Max(0,count-page),line));int delta=desired-FirstLine();SendMessage(edit.Handle,0xB6,IntPtr.Zero,new IntPtr(delta));UpdateScroll();}
    void UpdateScroll(){if(!multiline||!edit.IsHandleCreated)return;updating=true;int count=(int)SendMessage(edit.Handle,0xBA,IntPtr.Zero,IntPtr.Zero);int page=Math.Max(1,edit.ClientSize.Height/edit.Font.Height);scroll.UpdateRange(FirstLine(),Math.Max(0,count-page),page);updating=false;}
    public override string Text{get{return edit==null?base.Text:edit.Text;}set{if(edit==null)base.Text=value;else edit.Text=value;}}
    public void Clear(){Text="";}
    protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Parent==null?Theme.Card:Parent.BackColor);Shape.Paint(e.Graphics,new Rectangle(0,0,Width-1,Height-1),Theme.Field,edit!=null&&edit.Focused?Theme.Accent:Theme.Border,6);}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);edit.Focus();}
}

sealed class RadixChoice {
    public readonly int Value;readonly object title;
    public RadixChoice(int value,object text){Value=value;title=text;}
    public override string ToString(){var format=title as Func<string>;return format==null?title.ToString():format();}
}
static class NumericCodec {
    const string Digits="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz+/";
    public static int Width(int radix){int n=255,w=0;do{w++;n/=radix;}while(n>0);return w;}
    public static string FormatByte(int b,int radix){var s=new StringBuilder();do{s.Insert(0,Digits[b%radix]);b/=radix;}while(b>0);return s.ToString().PadLeft(Width(radix),'0');}
    public static string Encode(string value,int radix){return String.Join(" ",Encoding.UTF8.GetBytes(value).Select(b=>FormatByte(b,radix)))+" ";}
    static int Parse(string value,int radix){int n=0;foreach(char c in value){int digit=Digits.IndexOf(radix<=36?Char.ToUpperInvariant(c):c);if(digit<0||digit>=radix)return -1;n=n*radix+digit;if(n>255)return -1;}return n;}
    public static string Decode(string value,int radix,bool utf8,out string warning){
        if(radix==2)return Reader.DecodeDetailed(value,utf8,out warning);
        var groups=new System.Collections.Generic.List<string>();var chunk=new StringBuilder();int ignored=0,corrected=0,broken=0;
        foreach(char c in value){char v=radix<=36?Char.ToUpperInvariant(c):c;int d=Digits.IndexOf(v);if(d>=0&&d<radix){chunk.Append(v);continue;}
            if("OoОоøØΟο".IndexOf(c)>=0){chunk.Append('0');corrected++;continue;}
            if("Il|Іі".IndexOf(c)>=0){chunk.Append('1');corrected++;continue;}
            if(chunk.Length>0){groups.Add(chunk.ToString());chunk.Clear();}
            if(!Char.IsWhiteSpace(c)&&",;:_-".IndexOf(c)<0)ignored++;
        }
        if(chunk.Length>0)groups.Add(chunk.ToString());
        if(groups.Count==0)throw new FormatException(Ui.NoCode);
        int width=Width(radix);string flat=String.Concat(groups.ToArray());
        var bytes=new System.Collections.Generic.List<byte>();var result=new StringBuilder();
        Encoding enc=utf8?(Encoding)new UTF8Encoding(false,false):Encoding.GetEncoding(1251);
        Action flush=()=>{if(bytes.Count>0){result.Append(enc.GetString(bytes.ToArray()));bytes.Clear();}};
        Action<string> emit=s=>{int b=Parse(s,radix);if(b<0){flush();result.Append('\uFFFD');broken++;}else bytes.Add((byte)b);};
        bool allFixed=flat.Length%width==0;
        if(allFixed)for(int i=0;i<flat.Length;i+=width)if(Parse(flat.Substring(i,width),radix)<0){allFixed=false;break;}
        if(allFixed){for(int i=0;i<flat.Length;i+=width)emit(flat.Substring(i,width));}
        else foreach(string group in groups){if(group.Length<=width){emit(group);continue;}int i=0;for(;i+width<=group.Length;i+=width)emit(group.Substring(i,width));if(i<group.Length){flush();result.Append('\uFFFD');broken++;}}
        flush();string decoded=result.ToString();
        int bad=decoded.Count(c=>c=='\uFFFD');
        warning=(ignored+corrected+broken+bad>0)?Ui.Recovery.Format(corrected,ignored,bad):"";
        return decoded;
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
    readonly Label status, detail;Label hotkeyNote;DarkTextBox quickField;string lastQuickOutput;
    readonly Button toggle;
    int radix=2;
    public BinaryInputPanel() {
        BackColor=Theme.Card;ForeColor=Theme.Text;Font=Theme.Font(10);Size=new Size(710,168);Resize+=(s,e)=>Shape.RoundControl(this,8);Shape.RoundControl(this,8);
        var title=Theme.Label(Ui.Encoder,16,13,420,32,17,true);
        status=Theme.Label("",18,48,425,25,11,true);
        detail=Theme.Label("",18,75,680,26,10,false,true);
        toggle=new RoundedButton{Location=new Point(460,17),Size=new Size(233,42),Anchor=AnchorStyles.Top|AnchorStyles.Right};toggle.Click+=(s,e)=>SetEnabled(!enabled);
        var test=quickField=new DarkTextBox(false,false){Location=new Point(16,105),Size=new Size(677,29),Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right};
        var note=hotkeyNote=Theme.Label(Ui.TestHint,18,139,675,23,9,false,true);
        note.Tag=null;Controls.AddRange(new Control[]{title,status,detail,toggle,test,note});quickField.Submitted+=(s,e)=>EncodeQuickText();
        callback=HandleKey;SetEnabled(false);SetRadix(2);
    }
    public void SetRadix(int value){radix=value;detail.Text="UTF-8: A  →  "+NumericCodec.FormatByte(65,radix)+"  •  "+NumericCodec.Width(radix)+Ui.ByteWidth;}

    int[] reservedVks=new int[0],reservedMods=new int[0];
    public void SetReservedHotkeys(WidgetPrefs p){reservedVks=new[]{p.InputVk,p.CaptureVk,p.ReplaceVk};reservedMods=new[]{p.InputMods,p.CaptureMods,p.ReplaceMods};}
    bool IsReserved(int vk){int mods=(Down(VK_CONTROL)?2:0)|(Down(VK_SHIFT)?4:0)|(Down(VK_MENU)?1:0)|((Down(VK_LWIN)||Down(VK_RWIN))?8:0);for(int i=0;i<reservedVks.Length;i++)if(vk==reservedVks[i]&&mods==reservedMods[i])return true;return false;}
    void EncodeQuickText(){if(enabled||quickField==null||String.IsNullOrEmpty(quickField.Text)||quickField.Text==lastQuickOutput)return;lastQuickOutput=NumericCodec.Encode(quickField.Text,radix).TrimEnd();quickField.Text=lastQuickOutput;} 
    public bool ModeEnabled {get{return enabled;}} public event EventHandler ModeChanged;
    public void RefreshModeColors(){status.Text=enabled?Ui.ModeOn:Ui.ModeOff;toggle.Text=enabled?Ui.Disable:Ui.Enable;status.ForeColor=enabled?Theme.Accent:Theme.Muted;Theme.StyleButton(toggle,!enabled);Invalidate(true);}
    public void SetButtonScale(int scale){toggle.Font=Theme.Font(10*scale/100f,true);}
    public void SetHotkeyLabels(string inputKey,string replaceKey){if(hotkeyNote!=null)hotkeyNote.Text=Ui.QuickHint+inputKey+Ui.ModeHint+replaceKey+Ui.SelectionShortcut;}
    internal static bool GestureTestInput(bool modifiers,bool down){
        if(modifiers){var keys=new INPUT[2];keys[0]=new INPUT{type=1,data=new UNION{key=new KEY{vk=0x11,flags=down?0:KEYEVENTF_KEYUP}}};keys[1]=new INPUT{type=1,data=new UNION{key=new KEY{vk=0x10,flags=down?0:KEYEVENTF_KEYUP}}};return SendInput(2,keys,Marshal.SizeOf(typeof(INPUT)))==2;}
        var mouse=new INPUT{type=0,data=new UNION{mouse=new MOUSE{flags=down?8u:16u}}};return SendInput(1,new[]{mouse},Marshal.SizeOf(typeof(INPUT)))==1;
    }
    public static bool SendCtrlChord(ushort vk){
        var keys=new INPUT[4];
        keys[0]=new INPUT{type=1,data=new UNION{key=new KEY{vk=0x11}}};
        keys[1]=new INPUT{type=1,data=new UNION{key=new KEY{vk=vk}}};
        keys[2]=new INPUT{type=1,data=new UNION{key=new KEY{vk=vk,flags=KEYEVENTF_KEYUP}}};
        keys[3]=new INPUT{type=1,data=new UNION{key=new KEY{vk=0x11,flags=KEYEVENTF_KEYUP}}};
        return SendInput(4,keys,Marshal.SizeOf(typeof(INPUT)))==4;
    }
    public static bool IsPasswordFocus(){IntPtr fg=GetForegroundWindow();return fg!=IntPtr.Zero&&NativePassword(GetWindowThreadProcessId(fg,IntPtr.Zero));}
    public void SetEnabled(bool on) {
        if (on && hook == IntPtr.Zero) {
            hook = SetWindowsHookEx(WH_KEYBOARD_LL,callback,GetModuleHandle(null),0);
            if (hook == IntPtr.Zero) { on = false; MessageBox.Show(Ui.EnableError); }
        }
        enabled = on;
        status.Text = enabled ? Ui.ModeOn : Ui.ModeOff;
        status.ForeColor = enabled ? Theme.Accent : Theme.Muted;
        toggle.Text = enabled ? Ui.Disable : Ui.Enable;
        Theme.StyleButton(toggle,!enabled);
        if(ModeChanged!=null)ModeChanged(this,EventArgs.Empty);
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
        if (!enabled || message!=WM_KEYDOWN || IsReserved(vk) || Down(VK_CONTROL) || Down(VK_MENU) || Down(VK_LWIN) || Down(VK_RWIN) ||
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
            string binary=NumericCodec.Encode(printable,radix);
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