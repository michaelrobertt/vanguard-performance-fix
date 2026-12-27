<div align="center">

<img src="assets/logo.svg" width="88" alt="Processador com o núcleo 0 aceso" />

# Vanguard Performance Fix

Mantém o `vgc.exe`, serviço do Riot Vanguard, no núcleo 0 da CPU. Configure uma vez e o ajuste volta a cada inicialização.

[![CI](https://github.com/michaelrobertt/vanguard-performance-fix/actions/workflows/ci.yml/badge.svg)](https://github.com/michaelrobertt/vanguard-performance-fix/actions/workflows/ci.yml)
[![Versão](https://img.shields.io/github/v/release/michaelrobertt/vanguard-performance-fix?color=D13639&label=vers%C3%A3o)](https://github.com/michaelrobertt/vanguard-performance-fix/releases/latest)
![Windows 10 e 11 x64](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-1F1F1F)
![C# e .NET Framework 4.8](https://img.shields.io/badge/C%23-.NET%20Framework%204.8-1F1F1F)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-1F1F1F)](LICENSE)

[**Baixar para Windows**](https://github.com/michaelrobertt/vanguard-performance-fix/releases/latest/download/VanguardPerformanceFix.exe)

</div>

![Janela com o ajuste desativado e o modo Padrão escolhido](docs/desativado.png)

> [!WARNING]
> **Use por sua conta e risco.** Este projeto não tem vínculo com a Riot Games nem aprovação dela.
> Leia [Riot e Termos de Serviço](#riot-e-termos-de-serviço) antes de ativar.

## Modos

| Modo | Afinidade | Prioridade |
| --- | --- | --- |
| **Padrão** | Núcleo 0 (`0x1`) | A original do processo |
| **Forte** | Núcleo 0 (`0x1`) | Normal |
| **Mega Forte** | Núcleo 0 (`0x1`) | Abaixo do normal |

No PC em que o projeto foi criado, o `vgc.exe` roda com prioridade base 10, a da classe *Acima do normal*. Por isso, até o modo Forte reduz a prioridade.

## Como usar

1. Baixe e abra o `VanguardPerformanceFix.exe`. Não há instalador nem dependências.
2. Escolha um modo, clique em **Ativar** e confirme a autorização do Windows.
3. Confira o status. **Aplicado** quer dizer que o valor foi relido do Windows depois da mudança.
4. Feche a janela. O ajuste continua ativo e volta depois de reiniciar o PC.

Para remover, clique em **Desativar**. O `vgc.exe` volta aos valores originais, e a tarefa e os arquivos são apagados.

O executável não tem assinatura digital, então o SmartScreen pode mostrar um aviso. Compare o arquivo com o `SHA256SUMS.txt` da versão ou [compile você mesmo](#compilar).

![Janela com o modo Mega Forte aplicado e a persistência ativa](docs/ativo.png)

<sub>Imagens geradas pelo próprio app com dados de exemplo (`build.ps1 -Previa`).</sub>

## Vai melhorar meu FPS?

**Depende, e pode não mudar nada.** Se o `vgc.exe` quase não usa CPU no seu PC, há pouco a ganhar. O núcleo 0 também costuma receber trabalho do próprio Windows, então concentrar mais um processo nele pode até piorar em algumas máquinas.

Meça antes de decidir. O League of Legends grava o desempenho no fim de cada partida:

1. Jogue algumas partidas sem o ajuste e outras com ele, no mesmo modo de jogo.
2. Abra os arquivos `*_r3dlog.txt` em `C:\Riot Games\League of Legends\Logs\GameLogs`.
3. Compare `Average FPS`, `StdDev Frame Time` e `Max Frame Time`.

Antes disso, verifique o plano de energia do Windows. O modo *Economia de energia* costuma pesar bem mais do que o Vanguard.

## Riot e Termos de Serviço

**O que o app não faz:** não altera arquivos, memória, driver (`vgk.sys`) nem comunicação do Vanguard. Também não encerra nem desativa o anti-cheat, não interage com o jogo e não insiste quando o acesso é negado.

**O que ele faz:** usa APIs documentadas do Windows para limitar em qual processador o `vgc.exe` roda e com que prioridade. É o mesmo tipo de ajuste que o Gerenciador de Tarefas oferece.

**O risco:** os [Termos de Serviço da Riot](https://www.riotgames.com/en/terms-of-service) proíbem prejudicar medidas técnicas de proteção e usar programas de terceiros não autorizados que interajam com os serviços dela. A Riot pode entender que este app se enquadra nisso. Não há garantia de que o uso seja aceito ou livre de punição. A decisão é sua.

## Como funciona

```mermaid
flowchart LR
  UI["Janela<br/>sem administrador"] -- UAC --> I["Instalador"]
  I --> T["Tarefa agendada<br/>conta SYSTEM"]
  T --> M["Monitor<br/>a cada 3 s"]
  M -- afinidade e prioridade --> V["vgc.exe"]
  M --> E["estado.ini e monitor.log"]
  E --> UI
```

- **Persistência:** a tarefa inicia com o Windows e no login, e uma trava impede cópias simultâneas.
- **Segurança:** a tarefa roda como SYSTEM, então o executável e a configuração ficam em `Program Files`, onde um usuário comum não consegue alterá-los.
- **Reversão:** os valores originais são guardados antes da primeira mudança. Trocar de modo não os perde.
- **Acesso negado:** se o Vanguard recusar, o monitor registra o erro e só tenta de novo após 5 minutos.

```text
src/VanguardPerformanceFix/
├── Configuracao/    modos, caminhos, arquivos e log
├── Monitoramento/   ajuste do processo e laço de verificação
├── Persistencia/    tarefa agendada, instalação e remoção
└── Interface/       janela WPF
tests/               testes de unidade, integração e prévias
```

## Compilar

Basta o Windows 10 ou 11. O script usa o compilador que já vem no sistema:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Testar
```

O executável sai em `dist\`. Com o SDK do .NET, use `dotnet build src/VanguardPerformanceFix -c Release`. Prefira uma pasta de caminho curto, porque o compilador do Windows não aceita caminhos com mais de 260 caracteres.

O CI também instala o app de verdade em uma máquina limpa, com um `vgc.exe` falso, e confere a tarefa SYSTEM, a troca de modos e a remoção.

### Linha de comando

```text
VanguardPerformanceFix.exe --instalar Padrao|Forte|MegaForte
VanguardPerformanceFix.exe --desinstalar
```

## Licença

[MIT](LICENSE). Riot Games, Riot Vanguard, League of Legends e VALORANT são marcas da Riot Games, Inc.
