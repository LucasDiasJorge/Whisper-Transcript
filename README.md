# Whisper-Transcript

Aplicativo de console que captura audio do microfone e o transcreve localmente com Whisper.net (CPU). Os trechos reconhecidos aparecem no console e sao gravados com horario em um arquivo `.txt`.

## Requisitos

- Windows (a captura de audio usa NAudio `WaveIn`).
- .NET 10 SDK.
- Microfone disponivel.
- Conexao com a internet na primeira execucao de cada modelo, para baixar seus arquivos.

## Executar

Na raiz deste projeto, execute:

```powershell
cd .\src\WhisperTranscript
dotnet run -- --model Base --lang pt --out transcricao.txt --chunk 5
```

Na primeira execucao com cada modelo, ele sera baixado para a pasta `models` ao lado do executavel. Nas execucoes seguintes, o arquivo local sera reutilizado.

## Opcoes

| Opcao | Padrao | Descricao |
| --- | --- | --- |
| `--model` | `Base` | Modelo Whisper.net. Exemplos: `Tiny`, `Base`, `Small`, `Medium` e `LargeV3`. |
| `--lang` | `pt` | Idioma da transcricao: um codigo de idioma ou `auto` para deteccao automatica. |
| `--out` | `transcricao.txt` | Caminho do arquivo de saida. Caminhos relativos partem do diretorio atual. |
| `--chunk` | `5` | Duracao, em segundos, de cada bloco de audio enviado para transcricao. Deve ser maior que zero. |

O arquivo de saida recebe uma linha por trecho, no formato `[HH:mm:ss] texto`. O conteudo e acrescentado ao arquivo existente, sem apagar transcricoes anteriores. Para encerrar, pressione **Enter** ou **Ctrl+C**.

## Testes

Na raiz deste projeto, execute:

```powershell
dotnet test .\tests\WhisperTranscript.Tests\WhisperTranscript.Tests.csproj
```