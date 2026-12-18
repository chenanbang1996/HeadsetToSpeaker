using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

ApplicationConfiguration.Initialize();
Application.Run(new RouterForm());

sealed class RouterForm : Form
{
    readonly MMDeviceEnumerator devices = new();
    readonly ComboBox playback = new(), mic = new(), speaker = new();
    readonly TrackBar headphoneGain = Slider(), micInputGain = Slider(), speakerGameGain = Slider(), speakerMicGain = Slider();
    readonly NumericUpDown delay = new() { Minimum = 100, Maximum = 2000, Increment = 100, Value = 500, Width = 90 };
    readonly Label status = new() { AutoSize = true, Text = "就绪" };
    WasapiLoopbackCapture? loop; WasapiCapture? capture; WasapiOut? output;
    BufferedWaveProvider? gameBuffer, micBuffer;
    VolumeSampleProvider? speakerGameProvider, speakerMicProvider;
    CancellationTokenSource? pump;
    static TrackBar Slider() => new() { Minimum = 0, Maximum = 200, Value = 100, TickFrequency = 25, Width = 220 };
    public RouterForm()
    {
        Text = "耳机声音转音响"; Width = 620; Height = 480; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 2, RowCount = 8 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(layout);
        Add(layout,"耳机播放设备",playback); Add(layout,"耳机麦克风",mic); Add(layout,"音响输出",speaker);
        Add(layout,"耳机播放音量",headphoneGain); Add(layout,"耳机麦克风音量",micInputGain);
        Add(layout,"音响游戏声音",speakerGameGain); Add(layout,"音响麦克风声音",speakerMicGain); Add(layout,"转发延迟（毫秒）",delay);
        headphoneGain.Scroll += (_,_) => SetEndpointVolume(playback.SelectedItem as MMDevice, headphoneGain.Value);
        micInputGain.Scroll += (_,_) => SetEndpointVolume(mic.SelectedItem as MMDevice, micInputGain.Value);
        speakerGameGain.Scroll += (_,_) => { if(speakerGameProvider is not null) speakerGameProvider.Volume=speakerGameGain.Value/100f; };
        speakerMicGain.Scroll += (_,_) => { if(speakerMicProvider is not null) speakerMicProvider.Volume=speakerMicGain.Value/100f; };
        var start = new Button { Text = "开始转发", AutoSize = true }; start.Click += (_,_) => StartRouter();
        var stop = new Button { Text = "停止", AutoSize = true }; stop.Click += (_,_) => StopRouter();
        var buttons = new FlowLayoutPanel { AutoSize = true }; buttons.Controls.AddRange([start,stop]); Add(layout,"控制",buttons); Add(layout,"状态",status);
        LoadDevices(); FormClosing += (_,_) => StopRouter();
    }
    static void Add(TableLayoutPanel p,string label,Control c) { var row=p.RowCount-1; p.Controls.Add(new Label{Text=label,AutoSize=true,Anchor=AnchorStyles.Left},0,row); c.Dock=DockStyle.Fill; p.Controls.Add(c,1,row); p.RowCount++; }
    static void SetEndpointVolume(MMDevice? device,int value) { try { if(device is not null) device.AudioEndpointVolume.MasterVolumeLevelScalar=value/100f; } catch { } }
    void LoadDevices()
    {
        var outs=devices.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active).ToArray();
        var ins=devices.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active).ToArray();
        playback.Items.AddRange(outs); mic.Items.AddRange(ins); speaker.Items.AddRange(outs);
        if(outs.Length>0){playback.SelectedIndex=0;speaker.SelectedIndex=outs.Length>1?1:0;} if(ins.Length>0) mic.SelectedIndex=0;
    }
    void StartRouter()
    {
        StopRouter(); if(playback.SelectedItem is not MMDevice p || mic.SelectedItem is not MMDevice m || speaker.SelectedItem is not MMDevice s){status.Text="请先选择三个音频设备";return;}
        try {
            loop=new WasapiLoopbackCapture(p); capture=new WasapiCapture(m); var fmt=WaveFormat.CreateIeeeFloatWaveFormat(48000,2);
            gameBuffer=new BufferedWaveProvider(fmt){DiscardOnBufferOverflow=true,BufferDuration=TimeSpan.FromSeconds(3)};
            micBuffer=new BufferedWaveProvider(fmt){DiscardOnBufferOverflow=true,BufferDuration=TimeSpan.FromSeconds(3)};
            loop.DataAvailable += (_,e)=>gameBuffer.AddSamples(e.Buffer,0,e.BytesRecorded); capture.DataAvailable += (_,e)=>micBuffer.AddSamples(e.Buffer,0,e.BytesRecorded);
            loop.StartRecording(); capture.StartRecording(); output=new WasapiOut(s,AudioClientShareMode.Shared,false,100);
            speakerGameProvider=new VolumeSampleProvider(new WaveToSampleProvider(gameBuffer)){Volume=speakerGameGain.Value/100f};
            speakerMicProvider=new VolumeSampleProvider(new WaveToSampleProvider(micBuffer)){Volume=speakerMicGain.Value/100f};
            var mixer=new MixingSampleProvider([speakerGameProvider,speakerMicProvider]){ReadFully=true}; output.Init(mixer); output.Play();
            pump=new CancellationTokenSource(); _=Task.Run(async()=>{while(!pump.IsCancellationRequested){await Task.Delay((int)delay.Value,pump.Token).ContinueWith(_=>{});}}); status.Text="正在转发（两个设备输入分别进入缓冲）";
        } catch(Exception ex){StopRouter(); status.Text="启动失败："+ex.Message;}
    }
    void StopRouter(){pump?.Cancel(); output?.Stop(); loop?.StopRecording(); capture?.StopRecording(); output?.Dispose();loop?.Dispose();capture?.Dispose(); output=null;loop=null;capture=null;speakerGameProvider=null;speakerMicProvider=null;status.Text="已停止";}
}

