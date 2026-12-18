# Headset to Speaker

A small Windows audio router for gaming: keep the game on your headset, then mix the headset playback and headset microphone to a speaker.

## Features

- Select a headset playback endpoint, microphone input, and speaker output.
- Separate controls for headset playback level, headset microphone input level, forwarded game audio, and forwarded microphone audio.
- Uses Windows shared-mode WASAPI through NAudio. The headset and microphone remain the game's devices.

## Run

Download `HeadsetToSpeaker.exe` from the latest GitHub Release and run it. The release is a self-contained Windows x64 executable and does not require a separate .NET installation.

Choose the three devices in the app and select **Start forwarding**. For best results, keep the game in shared audio mode. Speaker sound may be picked up by the microphone; lower the speaker volume or mute the microphone forwarding if you hear feedback.

## Build from source

Requires the .NET 8 SDK on Windows.

```powershell
dotnet restore
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -o publish
```

## Known limitations

- The delay control is currently a placeholder; it does not yet add a configurable delay.
- Headset loopback captures the endpoint mix, which can include other apps playing through that headset.
- No acoustic echo cancellation or automatic device reconnection yet.

## License

No license has been selected yet. Until one is added, all rights are reserved by the copyright holder.
