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

[assembly:System.Reflection.AssemblyVersion("2.1.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("2.1.0.0")]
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
                for(int b=2;b<=36;b++){
                    string warning;string original="Hello Привет!";
                    string encoded=NumericCodec.Encode(original,b);
                    if(NumericCodec.Decode(encoded,b,true,out warning)!=original)return 30+b;
                    if(NumericCodec.Decode(encoded.Replace(" ",""),b,true,out warning)!=original)return 70+b;
                }
                {string w;if(NumericCodec.Decode("41 D0 90",16,true,out w)!="AА"||NumericCodec.Decode("065 208 144",10,true,out w)!="AА"||NumericCodec.Decode("101 320 220",8,true,out w)!="AА")return 110;}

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
        if(args.Length>0 && args[0]=="--ui-smoke"){using(var form=new Reader()){return form.Controls.Count>=6 ? 0:8;}}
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
    readonly ComboBox radix;
    int CurrentRadix { get { return ((RadixChoice)radix.SelectedItem).Value; } }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);try{int one=1;DwmSetWindowAttribute(Handle,20,ref one,4);}catch{}}
    public Reader() {
        Text="Binary Tools 2.1";
        ClientSize=new Size(754,688); MinimumSize=new Size(770,727);
        StartPosition=FormStartPosition.CenterScreen; BackColor=Theme.Background; ForeColor=Theme.Text; Font=Theme.Font(10);
        var title=Theme.Label("Binary Tools",24,13,300,42,24,true);
        var sub=Theme.Label("Ввод и обратный перевод  /  локально",26,53,380,25,10,false,true);
        var baseLabel=Theme.Label("СИСТЕМА СЧИСЛЕНИЯ",492,13,240,20,9,true,true);
        radix=Theme.Combo(492,34,238);
        foreach(int b in new int[]{2,8,10,16})radix.Items.Add(new RadixChoice(b,b==2?"BIN  ·  2 — Двоичная":b==8?"OCT  ·  8 — Восьмеричная":b==10?"DEC  ·  10 — Десятичная":"HEX  ·  16 — Шестнадцатеричная"));
        for(int b=3;b<=36;b++)if(b!=8&&b!=10&&b!=16)radix.Items.Add(new RadixChoice(b,"BASE "+b+"  ·  Основание "+b));
        radix.SelectedIndex=0;radix.Anchor=AnchorStyles.Top|AnchorStyles.Right;baseLabel.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        inputPanel=new BinaryInputPanel {Location=new Point(22,88),Size=new Size(710,168),Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right};
        var card=new Panel{Location=new Point(22,270),Size=new Size(710,396),BackColor=Theme.Card,Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right};
        var heading=Theme.Label("02  /  Обратный перевод",16,13,465,32,17,true);
        var tip=Theme.Label("Выдели код на экране или вставь его вручную.",18,47,650,25,10,false,true);
        capture=Button("Выбрать область  ·  F11",16,77,270,true);capture.Click+=async(s,e)=>await CaptureArea();
        decode=Button("Перевести",296,77,136,false);decode.Click+=(s,e)=>ShowDecoded();
        encoding=Theme.Combo(448,81,245);encoding.Items.AddRange(new object[]{"UTF-8 / ASCII","Windows-1251"});encoding.SelectedIndex=0;
        var lbl1=Theme.Label("ВХОДНОЙ КОД",17,126,650,22,9,true,true);
        raw=TextField(16,150,677,77,false);
        var lbl2=Theme.Label("РАСШИФРОВАННЫЙ ТЕКСТ",17,239,650,22,9,true,true);
        result=TextField(16,263,677,68,true);
        copy=Button("Копировать результат",16,344,201,false);copy.Click+=(s,e)=>{if(result.Text.Length>0)try{Clipboard.SetText(result.Text);status.Text="Скопировано.";}catch{status.Text="Буфер обмена занят."; }};
        status=Theme.Label("Ctrl+Shift+F11  •  Esc — отмена",230,344,461,46,9,false,true);
        card.Controls.AddRange(new Control[]{heading,tip,capture,decode,encoding,lbl1,raw,lbl2,result,copy,status});
        Controls.AddRange(new Control[]{title,sub,baseLabel,radix,inputPanel,card});
        raw.Enter+=(s,e)=>inputPanel.SetEnabled(false);
        raw.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;result.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;
        copy.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;status.Anchor=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        encoding.SelectedIndexChanged+=(s,e)=>{if(raw.Text.Length>0&&!busy)ShowDecoded();};
        radix.SelectedIndexChanged+=(s,e)=>{inputPanel.SetRadix(CurrentRadix);if(raw.Text.Length>0&&!busy)ShowDecoded();};
        inputPanel.SetRadix(CurrentRadix);
    }
    Button Button(string caption,int x,int y,int width,bool primary){var b=new Button{Text=caption,Location=new Point(x,y),Size=new Size(width,38)};Theme.StyleButton(b,primary);return b;}
    TextBox TextField(int x,int y,int w,int h,bool readOnly){return new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,ReadOnly=readOnly,Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Consolas",12),BackColor=Theme.Field,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle};}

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
            string warning;result.Text=NumericCodec.Decode(raw.Text,CurrentRadix,encoding.SelectedIndex==0,out warning);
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
static class Theme {
    public static readonly Color Background=Color.FromArgb(8,10,14), Card=Color.FromArgb(17,21,28), Field=Color.FromArgb(11,14,19), Border=Color.FromArgb(41,50,61), Text=Color.FromArgb(231,239,246), Muted=Color.FromArgb(149,163,177), Accent=Color.FromArgb(78,217,158);
    public static Font Font(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular);}
    public static Label Label(string text,int x,int y,int width,int height,float size=10,bool bold=false,bool muted=false){return new Label{Text=text,Location=new Point(x,y),Size=new Size(width,height),Font=Font(size,bold),ForeColor=muted?Muted:Text,BackColor=Color.Transparent};}
    public static void StyleButton(Button b,bool primary){
        b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=primary?0:1;b.FlatAppearance.BorderColor=Border;
        b.BackColor=primary?Accent:Color.FromArgb(25,32,40);b.ForeColor=primary?Background:Text;
        b.Font=Font(10,true);b.Cursor=Cursors.Hand;b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(112,235,181):Color.FromArgb(41,51,62);
        b.FlatAppearance.MouseDownBackColor=primary?Color.FromArgb(49,180,122):Color.FromArgb(52,64,77);
    }
    public static ComboBox Combo(int x,int y,int w){
        var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Location=new Point(x,y),Size=new Size(w,29),BackColor=Field,ForeColor=Text,Font=Font(10),FlatStyle=FlatStyle.Flat,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=26,IntegralHeight=false,DropDownHeight=280};
        c.DrawItem+=(s,e)=>{if(e.Index<0)return;bool sel=(e.State&DrawItemState.Selected)!=0;using(var bg=new SolidBrush(sel?Color.FromArgb(34,59,51):Field))e.Graphics.FillRectangle(bg,e.Bounds);TextRenderer.DrawText(e.Graphics,c.Items[e.Index].ToString(),c.Font,new Rectangle(e.Bounds.X+8,e.Bounds.Y,e.Bounds.Width-9,e.Bounds.Height),sel?Accent:Text,TextFormatFlags.VerticalCenter|TextFormatFlags.Left);};
        return c;
    }
}
sealed class RadixChoice {
    public readonly int Value;readonly string title;
    public RadixChoice(int value,string text){Value=value;title=text;}
    public override string ToString(){return title;}
}
static class NumericCodec {
    const string Digits="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    public static int Width(int radix){int n=255,w=0;do{w++;n/=radix;}while(n>0);return w;}
    public static string FormatByte(int b,int radix){var s=new StringBuilder();do{s.Insert(0,Digits[b%radix]);b/=radix;}while(b>0);return s.ToString().PadLeft(Width(radix),'0');}
    public static string Encode(string value,int radix){return String.Join(" ",Encoding.UTF8.GetBytes(value).Select(b=>FormatByte(b,radix)))+" ";}
    static int Parse(string value,int radix){int n=0;foreach(char c in value){int digit=Digits.IndexOf(Char.ToUpperInvariant(c));if(digit<0||digit>=radix)return -1;n=n*radix+digit;if(n>255)return -1;}return n;}
    public static string Decode(string value,int radix,bool utf8,out string warning){
        if(radix==2)return Reader.DecodeDetailed(value,utf8,out warning);
        var groups=new System.Collections.Generic.List<string>();var chunk=new StringBuilder();int ignored=0,corrected=0,broken=0;
        foreach(char c in value){char v=Char.ToUpperInvariant(c);int d=Digits.IndexOf(v);if(d>=0&&d<radix){chunk.Append(v);continue;}
            if("OoОоøØΟο".IndexOf(c)>=0){chunk.Append('0');corrected++;continue;}
            if("Il|Іі".IndexOf(c)>=0){chunk.Append('1');corrected++;continue;}
            if(chunk.Length>0){groups.Add(chunk.ToString());chunk.Clear();}
            if(!Char.IsWhiteSpace(c)&&",;:_-".IndexOf(c)<0)ignored++;
        }
        if(chunk.Length>0)groups.Add(chunk.ToString());
        if(groups.Count==0)throw new FormatException("Код в выбранной системе не найден.");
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
        warning=(ignored+corrected+broken+bad>0)?"Частичное восстановление: исправлено "+corrected+", пропущено "+ignored+", повреждено "+bad+".":"";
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
    readonly Label status, detail;
    readonly Button toggle;
    int radix=2;
    public BinaryInputPanel() {
        BackColor=Theme.Card;ForeColor=Theme.Text;Font=Theme.Font(10);Size=new Size(710,168);
        var title=Theme.Label("01  /  Ввод текста",16,13,450,32,17,true);
        status=Theme.Label("",18,48,425,25,11,true);
        detail=Theme.Label("",18,75,680,26,10,false,true);
        toggle=new Button{Location=new Point(460,17),Size=new Size(233,42),Anchor=AnchorStyles.Top|AnchorStyles.Right};toggle.Click+=(s,e)=>SetEnabled(!enabled);
        var test=new TextBox{Location=new Point(16,105),Size=new Size(677,29),Font=new Font("Consolas",11),ForeColor=Theme.Text,BackColor=Theme.Field,BorderStyle=BorderStyle.FixedSingle,Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right};
        var note=Theme.Label("Тестовое поле  •  Ctrl+Shift+F12  •  выключай перед вводом паролей",18,139,675,23,9,false,true);
        Controls.AddRange(new Control[]{title,status,detail,toggle,test,note});
        callback=HandleKey;SetEnabled(false);SetRadix(2);
    }
    public void SetRadix(int value){radix=value;detail.Text="UTF-8: A  →  "+NumericCodec.FormatByte(65,radix)+"  •  "+NumericCodec.Width(radix)+" знаков на байт";}

    public void SetEnabled(bool on) {
        if (on && hook == IntPtr.Zero) {
            hook = SetWindowsHookEx(WH_KEYBOARD_LL,callback,GetModuleHandle(null),0);
            if (hook == IntPtr.Zero) { on = false; MessageBox.Show("Не удалось включить преобразование. Обычный ввод сохранён."); }
        }
        enabled = on;
        status.Text = enabled ? "● РЕЖИМ ВКЛЮЧЁН" : "○ Обычный ввод";
        status.ForeColor = enabled ? Theme.Accent : Theme.Muted;
        toggle.Text = enabled ? "Выключить режим" : "Включить режим";
        Theme.StyleButton(toggle,!enabled);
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