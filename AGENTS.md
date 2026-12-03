# Regras do projeto

- Otimizar o consumo de tokens sem comprometer requisitos, qualidade, segurança ou testes. Manter as respostas finais concisas e limitar as atualizações intermédias ao que for necessário.
- Reutilizar código existente quando a licença o permitir e a solução for tecnicamente adequada. Registar origem, revisão e obrigações de qualquer incorporação.
- Manter a integração com o FM exclusivamente em leitura. Não escrever na memória, modificar o jogo ou contornar proteções do jogo ou do sistema operativo. Se a leitura for recusada, interromper a sincronização.
- Nunca publicar dados de carreiras, gravações ou extrações de memória. Usar dados sintéticos nos testes, documentação, exemplos e CI.
- Não inventar compatibilidades, endereços de memória, atributos ou evidências META. Indicar a origem, o build e o estado de validação das afirmações relevantes.
- Apresentar a eficácia tática como estimativa contextual e nunca como resultado garantido. Distinguir resultados de testes, heurísticas de adequação e dados em falta.
- Manter o leitor de memória independente do motor tático. Este deve aceitar um instantâneo tipado do plantel e funcionar com dados sintéticos num ambiente sem o jogo.
- Utilizar GitHub Actions com runners standard. Reservar a validação com o FM e a carreira para execução local autorizada.
