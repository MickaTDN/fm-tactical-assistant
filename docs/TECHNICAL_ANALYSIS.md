# Análise técnica do FM Tactical Assistant

Análise de 3 de dezembro de 2026. Foi inspecionado o código-fonte dos três projetos nas revisões indicadas abaixo. Os resultados no jogo são atribuídos ao utilizador ou aos autores que os publicaram.

## Viabilidade

**É viável avançar para um protótipo Windows de leitura e recomendação condicionada ao plantel.** Há evidência de leitura no computador-alvo e existe um catálogo comunitário de funções por fase para o build pretendido. A adequação do onze pode ser calculada localmente e de forma determinística. A classificação por eficácia exige resultados comparáveis do motor do FM27 e um catálogo de instruções validado. Até lá, a aplicação pode ordenar por adequação ao plantel e identificar separadamente as táticas com evidência empírica.

O alvo inicial é Windows 11 x64 e Steam. **2511875** é o identificador incorporado na versão de produto `27.1.1+2511875` do jogo e **26797085** é o Steam Build ID correspondente. Guardar também a identidade do módulo e a versão exata do leitor em cada validação. A configuração Ryzen 5 7500F e 32 GB de RAM é adequada, em princípio, para avaliar um plantel e um catálogo pequeno. Medir a latência e a RAM da sincronização no PC real, separando essa medição do cálculo tático. A RTX 4080 é dispensável para este desenho. [Identidade do build Steam][editor-build] · [Perfil Windows][libre-profile]

## Repositórios e reutilização

| Projeto e revisão inspecionada | Licença | Dependências principais | Compatibilidade com o alvo |
| --- | --- | --- | --- |
| [FMSuperScout][scout-src], `fc2a96d72281621e6a2e4fd700eda290aa7fb988` | MIT | Scanner C# `net8.0-windows` com Win32, sem pacotes NuGet declarados no projeto. A interface original usa Node.js e JavaScript sem dependências npm. A publicação do scanner prevê um executável autónomo Windows x64. | O utilizador leu 116 237 jogadores no FM 27.1.1 indicado. A versão do scanner usada nesse teste ainda é desconhecida. A [release v1.7.4][scout-release] documenta o FM 27.1 e o código agrupa a compatibilidade por versão principal/secundária. Falta confirmar campos e identidade exata do build no leitor derivado. |
| [FMLibreEditor][libre-src], `35a2c4c469e745fb2683032b7433fffc8e3e1d83` | GPL-3.0-or-later | Rust 1.90, edição 2024, crates de memória e domínio, `windows-sys`, Serde. A aplicação usa Tauri 2, React, TypeScript, Vite e WebView2 em Windows. | A matriz de `main` inclui o Steam 26797085. O perfil Windows relata 12 verificações num save e há comparações com os ecrãs de táticas e funções. A [release v0.5.6][libre-release] já lista o build e documenta o emparelhamento das vagas. A confirmação publicada do catálogo de 78 funções consta da revisão de `main` inspecionada. [Matriz na v0.5.6][libre-tag-compat] · [Notas na v0.5.6][libre-tag-tactics] |
| [fm-editor][editor-src], `ec53d12246dec7d978881c9a66867b32dbb4fba9` | GPL-3.0-or-later | Rust, edição 2024, `windows` em Windows, `libc` em Linux, eframe/egui e Serde. O diagnóstico de desenvolvimento usa Tokio/Axum. | A [release v0.5.1][editor-release] regista o build a partir de perfis importados e relata uma verificação de leitura num save em Linux/Proton, com 256/256 jogadores na amostra. A entrada resumida do README fala em perfis importados. A secção específica do build identifica a verificação posterior e o seu âmbito. |

Fontes para esta comparação. [Licença MIT][scout-license] · [Projeto do scanner][scout-project] · [Pacote da interface][scout-node] · [Licença e manifesto FMLibreEditor][libre-license] · [Dependências da interface FMLibreEditor][libre-ui] · [Matriz de compatibilidade][libre-compat] · [Licença e manifesto fm-editor][editor-license] · [Notas do build Steam][editor-build]

### Leitor escolhido

Adaptar o **scanner externo Windows do FMSuperScout**, começando pelo transporte e pelos descodificadores necessários. É a referência MIT mais próxima da prova no PC-alvo. O caminho normal usa permissões de consulta e leitura. O upstream também contempla uma repetição por clonagem de memória com permissões adicionais. No protótipo, usar apenas o caminho estritamente de leitura, com privilégios normais, sem clonagem, injeção, plugin, instalação na pasta do jogo, atalhos globais, servidor web ou dumps integrais. Auditar o conjunto de código compilado para garantir que expõe exclusivamente leitura. [Transporte Windows][scout-mem] · [Scanner CLI][scout-cli] · [Descodificação e exportação][scout-dump]

O MIT permite adaptar e redistribuir o código mantendo o aviso de direitos de autor e o texto de licença nas cópias ou partes substanciais. Fixar a revisão dos ficheiros incorporados e conservar os avisos. FMLibreEditor e fm-editor servem de referências para comportamento, métodos e validação. A incorporação de código, perfis, tabelas ou outros materiais protegidos destes projetos GPL exige verificar a licença e as obrigações de distribuição do trabalho derivado, incluindo GPL e código-fonte correspondente onde aplicável. A fronteira entre processos, por si só, é insuficiente para decidir essa questão. A proposta assume que a licença do projeto continua em aberto e que a primeira implementação usa apenas código MIT autorizado e trabalho original. [MIT][scout-license] · [GPL do FMLibreEditor][libre-gpl] · [GPL do fm-editor][editor-gpl]

Antes de distribuir, verificar os termos aplicáveis da Steam e da SEGA/Sports Interactive à leitura externa e à publicação do software. As licenças dos projetos de referência cobrem o respetivo código. A permissão relativa ao jogo, aos dados de terceiros e a materiais de outras fontes requer análise própria. A consulta do EULA aplicável ficou pendente devido à restrição de rede. [Página do FM27 na Steam][steam-fm]

## Dados disponíveis e lacunas

A contagem obtida no PC-alvo demonstra que um scanner conseguiu enumerar a base carregada. As capacidades abaixo resultam de inspeção do código e dos testemunhos publicados e têm de ser verificadas separadamente no leitor do projeto.

| Dados | Evidência disponível | Validação e tratamento previstos |
| --- | --- | --- |
| Clube treinado | FMSuperScout identifica treinadores humanos e associa-os a equipa/clube, com seleção quando há vários. FMLibreEditor tem uma vista do clube treinado e fm-editor usa a associação do treinador humano. | Confirmar identidade estável e UID, incluindo treinador sem clube, mudança de clube e ambiguidade. Pedir seleção quando houver dúvida. |
| Plantel | O FMSuperScout exporta UID do jogador, clube atual, clube de origem e tipo de equipa. FMLibreEditor lê plantéis e distingue empréstimos. | Comparar a lista da equipa principal no jogo. Distinguir inscritos, emprestados para dentro e para fora, reservas/sub-19 selecionáveis e transferências futuras. Evitar junções só por nome. |
| Lesões e castigos | FMLibreEditor tem leitores para lesões, datas de recuperação e jogos de suspensão restantes. O perfil do build corrige a data com evidência dos registos de lesões. fm-editor documenta estruturas médicas com testemunhos de outros builds. | Confirmar lesão, data, suspensão aplicável à competição, registo e outras ausências em ecrãs do FM. A presença de suspensões na memória não resolve por si só a elegibilidade por competição. Uma leitura falhada é estado desconhecido. |
| Condição e ritmo competitivo | FMLibreEditor expõe energia, ritmo, fadiga acumulada e moral, com escalas documentadas. fm-editor distingue campos mapeados a partir de fontes externas de campos confirmados no ecrã. | Definir data de referência, escala e indicadores de frescura após comparação no jogo. Mostrar indisponibilidade confirmada separadamente da penalização por condição conhecida. |
| Posições e familiaridade posicional | FMSuperScout lê valores e publica listas `posArr` e `posNat` transformadas por limiares. FMLibreEditor expõe a matriz posicional 1–20. | Preservar valores individuais validados e ausências. Familiaridade posicional, adequação a uma função e familiaridade com a tática treinada são conceitos diferentes. |
| Atributos e pé preferido | FMSuperScout lê atributos visíveis e valores por pé, mas exporta uma categoria derivada. FMLibreEditor expõe ambos os pés e grupos técnicos, mentais, físicos e de guarda-redes. | Validar a conversão para a escala de jogo, guardar a força de cada pé quando disponível e derivar o rótulo em pt-PT. |
| Características individuais | FMLibreEditor descodifica a máscara de movimentos preferidos. O JSON habitual do FMSuperScout não inclui essa lista. | Validar a associação dos identificadores aos movimentos exibidos, incluindo várias características no mesmo jogador. Tratar os efeitos táticos como qualitativos até haver evidência. |
| Ocultos, personalidade, CA e PA | FMSuperScout exporta CA/PA, personalidade e ocultos como consistência, jogos importantes, propensão a lesões e versatilidade. FMLibreEditor confirma cobertura semelhante no seu modelo. | Validação por coerência e proveniência quando o jogo não mostra diretamente o valor. Tornar a visualização opcional. A propensão a lesões é distinta de uma lesão atual. PA não é um critério para a escolha do onze imediato. |

A marca de disponibilidade deve admitir `disponível`, `indisponível` e `desconhecida`, com causa/data quando confirmadas. O agregador de detalhes do FMLibreEditor converte erros das listas médicas em listas vazias. O nosso contrato deve preservar a distinção para impedir que uma falha pareça ausência de lesões ou castigos. [Exportação do FMSuperScout][scout-dump] · [Plantéis][libre-squad] · [Detalhes][libre-details] · [Leituras médicas][libre-medical] · [Agregação][libre-session] · [Monitorização de familiaridade tática][libre-familiarity]

## Fórmulas encontradas

| Referência | Cálculo | Força da evidência |
| --- | --- | --- |
| FMSuperScout, META de jogadores de campo | Média ponderada na escala 1–20 pelos atributos presentes. Entre os pesos estão velocidade 20,5, aceleração 20,4, impulsão 11,6 e drible 9,8. | O código atribui os pesos a testes de atributos da comunidade FM-Arena para FM26. A distância entre duas notas é uma transformação do autor. A metodologia, as interações e a transferência para FM27 27.1.1 ficam por confirmar. |
| FMSuperScout, META de guarda-redes | Média ponderada separada, incluindo reflexos, agilidade e o oculto pressão. | Derivada de um reteste comunitário de FM24 citado no código. Transferência entre edições e previsão de resultados no FM27 por validar. |
| FMSuperScout, função | Média 2:1 entre atributos-chave e secundários presentes, com filtragem prévia por posições, para 19 funções. PA META reaplica pesos a uma projeção de atributos. | Heurísticas de adequação e de desenvolvimento. O conjunto de funções não cobre as combinações de fases do FM27. |
| FMLibreEditor, função | Média 3:1 por função; duas fases combinadas a 60/40 quando disponíveis. Reescala o intervalo 5–17 para 0–100 e multiplica por um fator de familiaridade posicional por escalões. | Os autores distinguem máscaras e atributos observados das ponderações definidas pelo editor. A probabilidade de contratação e o ranking de prospeção são independentes deste projeto. |
| fm-editor, posição e onze | Média posicional com pesos 3/2/1, convertida para 0–100 e multiplicada por familiaridade/20. A afetação húngara maximiza primeiro vagas preenchidas e depois o mérito total, garantindo jogadores distintos. | Os pesos são explicitamente provisórios. O algoritmo de afetação tem testes contra casos exaustivos pequenos. A otimização prova o máximo da função escolhida, sem medir resultados no jogo. |

Uma média calculada só sobre atributos presentes pode inflacionar a nota quando faltam valores relevantes. Tratar dados críticos em falta como avaliação incompleta e indicar cobertura para os restantes. Uma nota de atributos, o custo em CA e a adequação são medidas diferentes da eficácia observada em partidas. [Fórmulas FMSuperScout][scout-model] · [Testes de invariantes][scout-tests] · [Fórmulas FMLibreEditor][libre-model] · [Pesos posicionais][editor-ratings] · [Algoritmo de onze][editor-xi]

## Conhecimento tático para FM27

| Fonte | Uso proposto | Estado |
| --- | --- | --- |
| [Ecrãs de táticas e treinador do FM27][official-fm] | Fonte primária para as designações pt-PT, posições, funções, atributos realçados, instruções e opções disponíveis por fase, função e combinação de instruções. | Verificação local pendente. Registar nome, contexto e build, sem publicar ficheiros de idioma, imagens ou dados de carreira. |
| [FMLibreEditor, notas de táticas][libre-tactics] e [catálogo de funções][libre-model] | Inventário técnico para verificar o modelo por fase. Os autores reportam 78 associações de funções, 40 com bola e 38 sem bola. As formações em ambas as fases e a correspondência entre vagas foram comparadas com o ecrã em Windows Steam 26797085 para 4-2-3-1 e 4-3-3. | Há abreviaturas próprias do editor e pesos heurísticos. Os blocos associados a instruções foram observados, mas as notas não documentam uma descodificação integral das instruções de equipa e de jogador. |
| [Football Manager, notícias oficiais][official-fm] e [apoio SEGA][sega-support] | Identificar alterações de patch, mecânicas descritas pelos autores e termos oficiais. Usar o ecrã do jogo para fechar a lista de opções e a nomenclatura quando as notas forem gerais. | Consulta dos sítios externos bloqueada nesta sessão. |
| [FM-Arena][arena], [testes de atributos][arena-attributes] e [reteste de guarda-redes][arena-keepers] | Procurar tabelas com ensaios do FM27 e protocolos reproduzíveis. Os testes de FM26 e FM24 citados pelo FMSuperScout servem para formular hipóteses. | A origem das referências aos atributos foi verificada no código. A versão, a metodologia das tabelas e a existência de uma tabela comparável para este patch do FM27 ainda precisam de verificação direta. |
| [FM Scout][fm-scout] | Descoberta de táticas e variantes para teste, incluindo referências aos autores e instruções para as replicar. | Conteúdo comunitário. Avaliar o método de cada publicação e obter licença antes de redistribuir ficheiros ou textos. Consulta direta bloqueada nesta sessão. |

Construir primeiro o catálogo de funções e instruções a partir de observação local no FM27. Registar identificador interno, fase, posição, nome pt-PT, atributos exibidos e regras de combinação. Nas instruções, registar âmbito coletivo ou individual, opções, exclusões, dependências e valores predefinidos, com evidência para cada regra. Usar a configuração visível no jogo para introduzir manualmente os modelos táticos. A primeira versão pode cobrir um conjunto pequeno, completo e reproduzível de táticas; a leitura da tática ativa e a importação de ficheiros de tática são desnecessárias para recomendar esse conjunto. [Observações comunitárias por fase][libre-tactics]

### Evidência para ordenar táticas

- Guardar cada observação com fonte, versão do jogo, versão do motor quando identificada, patch, tática e variante exatas, universo de teste, qualidade dos plantéis, adversários, número de partidas, métricas e incerteza quando publicada. Guardar a data de consulta, licença e distinção entre teste controlado, comparação observacional e relato anedótico.
- Comparar táticas no mesmo protocolo. Num teste próprio futuro, usar as opções normais do jogo, mesma liga, calendário e regras, plantéis de vários níveis, uma tática de referência fixa e repetições independentes. Comparar pontos por jogo como métrica principal e diferença de golos como diagnóstico. Publicar método e agregados permitidos, incluindo dimensão amostral e dispersão, sem publicar carreiras ou extrações.
- Usar variantes que alteram um fator de cada vez para avaliar instruções; usar ensaios da tática completa para medir interações. Reservar plantéis ou séries independentes para confirmação depois de escolher as variantes. Resultados de outro motor/patch, séries curtas ou testes sem controlo geram hipóteses. Evitar somar efeitos atribuídos a instruções isoladas.
- Mostrar separadamente o resultado dos testes e a adequação estimada ao plantel. Classificar as táticas compatíveis primeiro pela força e contexto da evidência comparável, usando a adequação para ordenar opções com evidência semelhante. Fora desse conjunto, apresentar explicitamente recomendações exploratórias por adequação. Mostrar menos de três quando faltarem opções válidas e indicar o motivo.

## Arquitetura proposta

Um executável desktop Windows x64, em **C# e WPF** sobre uma versão .NET LTS suportada, com bibliotecas separadas para o leitor e o domínio. Validar o scanner de referência na versão de destino do .NET antes de o integrar. WPF permite uma interface nativa e localização `pt-PT` através de recursos, sem servidor HTTP local, Node.js ou Rust na distribuição. O motor e os testes com dados sintéticos podem correr sem Windows. A proposta mantém a porta aberta para outra interface sem alterar o leitor ou os cálculos.

| Módulo | Responsabilidade |
| --- | --- |
| **Leitor Windows** | Implementar um contrato de leitura explícito e devolução de estado. Confirmar build e identidade do módulo com perfis reconhecidos, verificar limites e coerência de relações, ler os dados necessários da equipa treinada e formar um instantâneo imutável. Recusar builds desconhecidos ou amostras incoerentes. Manter perfis e endereços internos fora dos contratos do motor. |
| **Modelo do plantel** | Representar jogadores, equipa, atributos, pés, posições, disponibilidade, origem e qualidade de cada leitura. Associar o instantâneo a uma sessão de jogo e data. Invalidar a seleção quando o jogo fechar, a carreira mudar ou o clube trocar. Distinguir dados antigos de dados atuais. |
| **Base de conhecimento** | Documentos JSON locais com versão de esquema, versão do catálogo, compatibilidade e fontes. Táticas com um identificador por vaga ligam uma posição e função com bola a uma posição e função sem bola do mesmo jogador. Guardar mentalidade e instruções com validação de combinações. Separar catálogo, modelos e resultados de testes. Atualizar por uma nova versão validada dos dados e permitir regressar à anterior. |
| **Motor tático** | Filtrar modelos pelos bloqueios e pelas regras do catálogo. Calcular adequação por vaga às duas fases usando requisitos e pesos transparentes. Afinidades de pé e características entram apenas quando a regra tem uma justificação explícita. Usar disponibilidade confirmada como restrição; sinalizar casos desconhecidos e separar alertas de condição do valor da função. |
| **Interface WPF** | Sincronização a pedido, estado da ligação, configuração de bloqueios, comparação lado a lado, onze e banco, explicação das notas e das lacunas. Resolver conflitos de bloqueio com uma mensagem específica. Aplicar a tática manualmente no jogo. |

Para cada modelo, formar uma matriz de adequação de jogadores por vaga. Reservar primeiro as afetações obrigatórias e resolver a afetação máxima no restante, por exemplo com o algoritmo húngaro, usando uma implementação de licença compatível ou original. A mesma pessoa ocupa a vaga correspondente nas duas fases; os dois desenhos nunca escolhem onzes independentes. Bloqueios contraditórios ou falta de jogadores elegíveis podem tornar um modelo inviável. O banco pode ser escolhido com uma heurística simples de cobertura de vagas, guardando a restrição de unicidade e o limite da competição quando conhecido. Fixar desempates determinísticos e explicar os pontos fortes, as carências e a cobertura por fase. [Referência de afetação global][editor-xi]

Fazer a primeira sincronização apenas quando pedida e preferir a leitura seletiva do clube. Se a implementação inicial exigir enumerar a base, filtrar em memória, descartar os dados alheios ao clube e medir custo e consistência antes de otimizar. Trabalhar com acesso normal, falhar em segurança perante acesso recusado e oferecer modo sem ligação com plantel sintético ou introduzido manualmente. Os diagnósticos podem conter versão, duração e classes de erro, sem conteúdo de memória ou dados identificáveis do plantel.

## Riscos, decisões e critérios para avançar

| Risco ou incógnita | Critério de validação |
| --- | --- |
| Atualizações do jogo e perfis que parecem funcionar parcialmente | Registar a versão exata do FMSuperScout usado no teste de 116 237 jogadores e cruzar a identidade do build. Num protótipo, comparar o clube e o plantel completos e amostrar titulares, suplentes, guarda-redes, emprestados e jogador-treinador. Testar jogo fechado, sem carreira, troca de carreira, leituras parciais e build desconhecido. |
| Dados plausíveis com semântica errada ou incoerentes durante a leitura | Verificar amostras campo a campo nos ecrãs de plantel, perfil e tática. Validar uma lesão, uma suspensão e o âmbito de competição, uma característica individual, os pés e as duas fases. Marcar explicitamente campos sem testemunho. Invalidar instantâneos se a sessão mudar durante a leitura. |
| Compatibilidade jurídica e distribuição | Verificar os termos aplicáveis e a licença de cada artefacto antes da distribuição. Documentar a origem dos ficheiros reutilizados. Manter leituras locais e excluir bancos reais, dumps e gravações do repositório, CI, relatórios e publicações. |
| Evidência META insuficiente ou enviesada | Só atribuir evidência específica do FM27 a testes cujo build, tática e protocolo estejam identificados. Reportar o efeito de alteração de pesos e a sensibilidade a plantéis diferentes. Se as fontes não forem comparáveis, limitar o ranking a adequação declarada e mostrar o estado da evidência. |
| Interações e tradução das instruções | Validar os nomes pt-PT, as restrições e as combinações por fase no ecrã da versão-alvo. Cada modelo publicado deve poder ser reproduzido manualmente. Cobertura integral do catálogo ainda por demonstrar. |

A primeira implementação pode avançar em duas frentes independentes. O leitor deve começar com identificação do build e um instantâneo mínimo, seguido de comparação no Windows real. Em paralelo, o domínio deve começar com dados sintéticos e um conjunto reduzido de modelos táticos verificados no jogo. Em GitHub Actions, usar runners standard, com compilação Windows e testes de domínio, validação do catálogo, afetação, disponibilidade desconhecida, dados parciais, bloqueios incompatíveis e estabilidade do ranking. Reservar os testes de integração ao Windows do utilizador, sem enviar resultados com dados da carreira para o CI. Esta fase foi documental e não executou jogos, binários de terceiros ou testes de desempenho.

[scout-src]: https://github.com/mavarobli/FMSuperScout/tree/fc2a96d72281621e6a2e4fd700eda290aa7fb988
[scout-license]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/LICENSE
[scout-project]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/scanner/FMSuperScout.Scanner.csproj
[scout-node]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/package.json
[scout-release]: https://github.com/mavarobli/FMSuperScout/releases/tag/v1.7.4
[scout-mem]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/core/MemScan.Win.cs
[scout-cli]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/scanner/Program.cs
[scout-dump]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/core/Dumper.cs
[scout-model]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/app/app.js#L1527-L1722
[scout-tests]: https://github.com/mavarobli/FMSuperScout/blob/fc2a96d72281621e6a2e4fd700eda290aa7fb988/test/README.md
[libre-src]: https://github.com/tozmoz/FMLibreEditor/tree/35a2c4c469e745fb2683032b7433fffc8e3e1d83
[libre-license]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/Cargo.toml
[libre-ui]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/app/package.json
[libre-gpl]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/LICENSE
[libre-profile]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/profiles/fm27/steam-26797085.toml
[libre-compat]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/docs/COMPATIBILITY.md
[libre-release]: https://github.com/tozmoz/FMLibreEditor/releases/tag/v0.5.6
[libre-tag-compat]: https://github.com/tozmoz/FMLibreEditor/blob/v0.5.6/docs/COMPATIBILITY.md
[libre-tag-tactics]: https://github.com/tozmoz/FMLibreEditor/blob/v0.5.6/docs/recon/fm27-tactics-and-value.md
[libre-squad]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/crates/fmlibre-core/src/squad.rs
[libre-details]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/crates/fmlibre-core/src/details.rs
[libre-medical]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/crates/fmlibre-core/src/medical.rs
[libre-session]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/crates/fmlibre-core/src/session.rs#L698-L705
[libre-familiarity]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/crates/fmlibre-core/src/familiarity.rs
[libre-tactics]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/docs/recon/fm27-tactics-and-value.md
[libre-model]: https://github.com/tozmoz/FMLibreEditor/blob/35a2c4c469e745fb2683032b7433fffc8e3e1d83/crates/fmlibre-core/src/scouting.rs
[editor-src]: https://github.com/barak14/fm-editor/tree/ec53d12246dec7d978881c9a66867b32dbb4fba9
[editor-license]: https://github.com/barak14/fm-editor/blob/ec53d12246dec7d978881c9a66867b32dbb4fba9/Cargo.toml
[editor-gpl]: https://github.com/barak14/fm-editor/blob/ec53d12246dec7d978881c9a66867b32dbb4fba9/LICENSE
[editor-build]: https://github.com/barak14/fm-editor/blob/ec53d12246dec7d978881c9a66867b32dbb4fba9/docs/fm27/memory-layout.md#steam-2711-build
[editor-release]: https://github.com/barak14/fm-editor/releases/tag/v0.5.1
[editor-ratings]: https://github.com/barak14/fm-editor/blob/ec53d12246dec7d978881c9a66867b32dbb4fba9/src/ratings.rs
[editor-xi]: https://github.com/barak14/fm-editor/blob/ec53d12246dec7d978881c9a66867b32dbb4fba9/src/best_xi.rs
[official-fm]: https://www.footballmanager.com/
[sega-support]: https://support.sega.com/
[arena]: https://fm-arena.com/
[arena-attributes]: https://fm-arena.com/table/26-player-attributes-testing/
[arena-keepers]: https://fm-arena.com/thread/18816-fm24-i-re-tested-the-goalkeeper-s-attributes-using-newer-test-league/
[fm-scout]: https://www.fmscout.com/
[steam-fm]: https://store.steampowered.com/app/4530370/
