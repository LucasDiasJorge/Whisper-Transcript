# Whisper-Transcript

Captura o microfone (NAudio) e transcreve com Whisper.net (CPU), anexando o texto em um `.txt`.

```powershell
cd src/WhisperTranscript
dotnet run -- --model Base --lang pt --out transcricao.txt --chunk 5
```

- `--model`: `Tiny`, `Base`, `Small`, `Medium`, `LargeV3`... (baixado na primeira execucao para `bin/.../models`)
- `--lang`: codigo do idioma ou `auto`
- `--chunk`: segundos de audio por bloco transcrito

Pare com Enter ou Ctrl+C.