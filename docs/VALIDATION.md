# Protótipo de plantel e homologação

## Estado da integração

**A leitura real está desativada nesta revisão.** Em 3 de dezembro de 2026, foi tentada a consulta do EULA do jogo, do contrato de subscrição Steam e dos termos da SEGA. O proxy da sessão devolveu HTTP 403 ao estabelecer as ligações. A aplicabilidade e o conteúdo desses termos continuam por verificar. Não houve acesso ao processo do jogo durante a implementação. [EULA na Steam](https://store.steampowered.com/eula/4530370_eula_0) · [Contrato de subscrição Steam](https://store.steampowered.com/subscriber_agreement/) · [Termos SEGA](https://www.sega.com/EULA)

Antes de integrar a leitura efetiva, registar numa alteração revista os documentos consultados, a data, a versão e as cláusulas aplicáveis ao leitor externo e à sua distribuição. Confirmar que o uso pretendido é admitido e que o jogo permite a leitura com permissões normais. Manter `TermsPermitExternalReading` fechado se a revisão continuar pendente ou identificar um impedimento. A aplicação distribuída não tem opção de execução, ficheiro de configuração ou variável de ambiente para abrir este acesso.

## Licença e superfície nativa

| Origem MIT, revisão `fc2a96d72281621e6a2e4fd700eda290aa7fb988` | Adaptação |
| --- | --- |
| [core/MemScan.Win.cs][win] | Consulta de regiões, leitura e classificação RTTI. |
| [core/MemScan.cs][mem] | Ponteiros e formatos das strings. |
| [core/Fields.cs][fields] | Campos FM27, escalas e relações usadas pelo leitor. |
| [core/Dumper.cs][dumper] | Percurso da seleção, associação clube–treinador, empréstimos e descodificação de jogadores. |

A [licença MIT original](../licenses/FMSuperScout-MIT.txt) acompanha o executável. Foram usados os factos de identificação Steam e PE descritos na [análise técnica](TECHNICAL_ANALYSIS.md). A implementação usa os descodificadores MIT e código original, sem incorporar código ou perfis dos editores GPL.

O ponto de entrada termina antes de procurar o processo enquanto os termos estiverem pendentes. Com essa verificação concluída, o leitor exige um único `fm.exe` em instalação Steam com App ID 4530370 e Build ID 26797085, versão de produto `27.1.1+2511875`, imagem PE x64 e identidade do módulo mapeado igual à esperada. A enumeração do Windows usa `OpenProcess` com consulta e leitura (`0x0410`), `GetProcessTimes`, `VirtualQueryEx` e `ReadProcessMemory`. Uma recusa do Windows termina a leitura. A aplicação usa o manifesto `asInvoker`, sem pedido de elevação. A auditoria na CI verifica a licença, a lista de importações, a máscara de acesso e o manifesto.

A leitura fica em memória e o modelo apresentado contém apenas jogadores ligados ao clube treinado. O leitor usa endereços temporários para resolver relações e verificar continuidade. Não há ficheiros de saída, telemetria, pedidos de rede, gravações ou extrações de memória na aplicação. A pasta publicada inclui o runtime .NET Windows x64 e deve ser extraída inteira.

## Checklist local

Antes da leitura efetiva, complete a revisão de termos acima. Depois, use Windows 11 x64, Steam, uma carreira local de um jogador e a mesma versão do FM e do FMSuperScout para ambas as leituras.

- [ ] Registar as versões exatas do executável e do scanner de comparação, o Build ID da Steam e a versão de produto. Verificar a recusa de um build diferente, de uma instalação diferente e de módulos ausentes ou duplicados. O processo deve correr com os privilégios normais da sessão.
- [ ] Validar estados sem jogo, durante o arranque, sem carreira carregada, com leitura recusada e com mais de um treinador elegível. A aplicação deve limpar a tabela quando deixa de ter um instantâneo válido. Usar testes sintéticos para a recusa de acesso quando não houver uma situação normal de reprodução.
- [ ] Comparar o clube por identidade estável e confirmar o plantel da equipa principal, reservas e jovens no FM e na vista do clube do FMSuperScout. Incluir uma mudança de equipa entre duas leituras e um jogador-treinador, se existir.
- [ ] Cruzar os empréstimos recebidos e cedidos, incluindo um jogador que permaneça na lista do clube de origem. Considerar o clube que detém o contrato e a inscrição observada nas equipas. Ausência de confirmação deve aparecer como desconhecida.
- [ ] Para titulares, suplentes, jovens e guarda-redes, comparar UID, nome, atributos técnicos, mentais, físicos e de guarda-redes, CA/PA e ocultos. O FM é a referência dos valores visíveis. O FMSuperScout permite uma comparação adicional dos ocultos e de CA/PA, com as limitações de duas leituras com origem comum.
- [ ] Comparar familiaridade posição a posição com o ecrã do FM e verificar separadamente os valores por pé. O FMSuperScout mostra categorias de posição e de pé, pelo que a coincidência da categoria não confirma cada valor numérico.
- [ ] Confirmar que idade, características individuais e disponibilidade permanecem desconhecidas até haver fonte fiável. A próxima data de jogo não permite calcular a idade com exatidão. Propensão para lesões e situação contratual não provam disponibilidade. Antes de suportar disponibilidade, validar lesões e suspensões no contexto da competição e da data da carreira.
- [ ] Fechar o processo, sair para o menu, mudar de carreira, voltar a carregar a mesma carreira e mudar de clube durante ou após a sincronização. Confirmar que a tabela é invalidada e que uma leitura interrompida não apresenta um plantel reduzido como completo. Medir a latência e a RAM na carreira de 116 237 jogadores.

Guardar apenas o resultado das verificações, versão, duração e motivos genéricos de erro. Manter nomes, UIDs, imagens com dados de plantel, ficheiros de carreira e memória no computador de teste.

## Limites da implementação

- A deteção usa a classe do treinador humano, a relação contrato–equipa–clube e a relação inversa do treinador. Entradas da seleção ilegíveis, ambiguidades ou UIDs repetidos invalidam a captura. Atributos escalares ilegíveis surgem como desconhecidos. O leitor recusa extrapolar a idade, os movimentos preferidos ou a elegibilidade.
- A classificação de equipas e os empréstimos dependem dos tipos e das relações observáveis nas seleções carregadas. Um empréstimo de saída exige uma seleção externa observada. Quando só é conhecido o contrato ou falta uma seleção externa, o estado pode permanecer desconhecido. Os limites de tempo e de leitura devem ser avaliados no PC-alvo.
- A continuidade usa identidade do processo, treinador, clube, vetores, ligações indiretas e UIDs. Há nova verificação antes de publicar o instantâneo e sondagem de segundo a segundo enquanto é mostrado. Um recarregamento que reutilize todos os endereços e valores observados pode escapar à sondagem. Até haver um marcador de carreira validado, o instantâneo expira ao fim de 30 segundos, exigindo nova sincronização. Estas verificações não tornam a memória em execução uma captura atómica.
- As verificações automatizadas usam uma imagem de memória construída em código, com clubes e jogadores fictícios. Cobrem o caminho de descodificação, contratos e seleções, identidade de build, política bloqueada e invalidação. Não executam o FM nem autenticam a origem de um executável. O teste de arranque Windows verifica que a janela em modo sintético permanece em execução, sem substituir a homologação visual ou com o jogo.

[win]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/core/MemScan.Win.cs
[mem]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/core/MemScan.cs
[fields]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/core/Fields.cs
[dumper]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/core/Dumper.cs
