# FM Tactical Assistant

Aplicação Windows em português de Portugal, em fase de análise. O objetivo é recomendar até três táticas para o FM27 com base nos testes disponíveis para o motor de jogo e na adequação ao plantel treinado.

O primeiro alvo é **Windows 11 x64, Steam, FM 27.1.1 + 2511875**. Um teste do utilizador carregou 116 237 jogadores no FMSuperScout. A validação do futuro leitor inclui comparar os campos táticos com o que o FM mostra nesse build.

## Âmbito previsto

- Sincronizar o plantel em modo de leitura e avaliar os jogadores por posição e função.
- Recomendar formações, funções com e sem bola, mentalidade, instruções coletivas e individuais, titulares e suplentes.
- Bloquear jogadores, posições, funções, formações ou instruções e comparar as alternativas compatíveis.
- Manter uma base de conhecimento META versionada, com fontes, contexto de teste e grau de confiança.

A aplicação destina-se a carreiras locais de um jogador. Pesquisa de jogadores e equipa técnica, análise de adversários, assistência durante partidas, IA local, APIs pagas e alterações ao jogo ficam fora do âmbito.

[Análise de viabilidade, fontes e critérios de validação](docs/TECHNICAL_ANALYSIS.md) · [Regras permanentes do repositório](AGENTS.md)

## Protótipo de plantel

Em Windows x64, descarregue o artefacto `fm-tactical-assistant-win-x64` de uma execução bem-sucedida do GitHub Actions. Extraia a pasta completa e abra `FmTacticalAssistant.Desktop.exe`. Selecione **Dados sintéticos** para experimentar o plantel e os detalhes. A aplicação também aceita o argumento `--synthetic`.

A sincronização real requer uma compilação local de homologação para uso pessoal numa carreira local individual. O artefacto da CI usa a compilação normal, com dados sintéticos. Consulte os passos e as limitações no [guia de homologação](docs/VALIDATION.md).

Para compilar em Windows com o SDK .NET 10 e executar as verificações sintéticas:

```powershell
dotnet build FmTacticalAssistant.slnx -c Release
dotnet run --project tests/FmTacticalAssistant.Tests -c Release --no-build
./scripts/Audit-Reader.ps1
```
