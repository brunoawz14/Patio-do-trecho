# Revisão do editor e estrutura do save

## Onde ler o código

| Arquivo | Responsabilidade |
| --- | --- |
| Editor.cs | Descoberta de slots, interface, temas, edição e apoio por Pix. |
| SaveFormat.cs | Leitura dos formatos SiiNunit, BSII e do contêiner ScsC. |
| SaveDocument.cs | Mapeamento dos campos, validação, gravação, restauração e cálculo de nível. |
| Setup.cs | Instalação e desinstalação por usuário no Windows. |
| Build.ps1 | Compilação do aplicativo portátil e do instalador. |

## Estrutura de um perfil local

- `Documents/Euro Truck Simulator 2/profiles/<perfil>/save/<slot>/game.sii` guarda o estado do jogo. O nome da pasta do perfil pode estar codificado em hexadecimal.
- `info.sii` é o arquivo de informações do slot. O editor grava apenas no `game.sii` selecionado.
- Um perfil pode ter saves manuais, autosaves de viagem e autosaves de entrega. Cada slot tem seu próprio saldo e sua própria progressão.
- O editor lista perfis locais em `profiles`. Use a seleção manual para abrir um arquivo de uma cópia de trabalho em outra pasta.

| Campo na interface | Unidade e campo no game.sii |
| --- | --- |
| Saldo (€) | `bank.money_account`, no banco apontado por `economy.bank`. |
| Experiência | `economy.experience_points`. |
| Nível | Calculado a partir do XP segundo a curva do jogo base. Ao editar o nível, grava-se o XP mínimo correspondente. |
| Licenças ADR | `economy.adr`, máscara de seis bits. |
| Longa distância | `economy.long_dist`. |
| Carga de alto valor | `economy.heavy`. |
| Carga frágil | `economy.fragile`. |
| Entrega urgente | `economy.urgent`. |
| Direção econômica | `economy.mechanical`. |

## Como a gravação funciona

1. O editor identifica o formato pelo cabeçalho. Se preciso, converte o conteúdo para uma representação textual.
2. Procura a unidade `economy` do perfil. Para achar o banco certo, segue a referência em `economy.bank`. Isso evita usar o primeiro campo de XP ou saldo que apareça no arquivo.
3. Valida os novos valores e troca apenas os números-alvo no texto. Em seguida, lê o resultado em memória e confirma que os campos têm os valores solicitados.
4. Com o ETS2 fechado, escreve um temporário na mesma pasta. Antes de substituir, confere novamente se o jogo está fechado e compara o arquivo do disco com a cópia aberta.
5. Substitui o arquivo e conserva os bytes do original em `game.sii.rotasave.<data-id>.bak`. Ao restaurar um backup, guarda também a versão que está sendo substituída.

## Pontos que afetam o beta

### Revisão do código da versão 0.6.1

| Prioridade | Achado | Próximo ajuste |
| --- | --- | --- |
| Alta | Em `SaveFormat.cs`, o conversor de BSII escreve uma string vazia quando encontra um ordinal ausente no esquema. A gravação faz a conversão do arquivo inteiro, e a conferência em `SaveDocument.cs` compara apenas os campos editáveis. | Se um ordinal não puder ser interpretado, interromper a conversão com o nome da unidade e do campo. Conferir o arquivo no ETS2 antes de ampliar o beta. |
| Média | A restauração fica disponível só depois de abrir o save atual. Um arquivo ilegível impede a recuperação pela interface, mesmo que exista um backup válido. | Oferecer restauração a partir do slot selecionado, com validação do backup antes da troca. |
| Média | O instalador troca os executáveis antes de criar o atalho e o registro de desinstalação. Uma falha nas etapas finais pode deixar uma instalação parcial. | Definir reversão das etapas ou comunicar e recuperar o estado parcial na próxima execução. |
| Manutenção | `Editor.cs` mistura tema, controles gráficos, descoberta de saves, fluxo de edição e Pix. | Extrair os componentes visuais e a leitura da lista de saves. A camada de persistência já tem uma divisão própria e pode ficar como está. |

### Ordem de leitura

1. Em `Editor.cs`, leia `Discover`, `LoadSlot` e `ShowDocument` para entender como o perfil, o slot e os valores aparecem na tela.
2. Em `SaveDocument.cs`, acompanhe o construtor, `Save` e `Replace`. O construtor mapeia os campos e seus offsets. `Save` aplica os números novos. `Replace` grava o temporário e preserva o original.
3. Em `SaveFormat.cs`, comece em `Decode` e siga até `Unwrap` e `BinarySii` para entender a diferença entre abrir um save em texto e converter um save binário.
4. Em `Editor.cs`, leia `Persist` e `ShowSupport` para ver como a confirmação de gravação dispara o convite opcional de Pix.
5. Em `Build.ps1` e `Setup.cs`, acompanhe a compilação e como o instalador carrega e verifica a cópia embutida do aplicativo.

| Ponto | Consequência |
| --- | --- |
| Conversão de ScsC/BSII para SiiNunit | A reabertura pelo editor verifica os campos gravados. A aceitação do save convertido também precisa ser verificada dentro do ETS2 com os mods ativos. |
| Validação dos campos | O leitor espera uma unidade `economy` única e os campos mapeados presentes. Builds ou mods com um esquema diferente podem ser rejeitados. |
| Restauração na interface | A interface precisa conseguir abrir o slot atual antes de oferecer restauração. Se o arquivo atual estiver ilegível, a recuperação exige usar o arquivo de backup diretamente fora do editor. |
| Steam Cloud | A detecção automática cobre perfis locais. Faça o primeiro teste em um save local. |
| Instalador | Beta para Windows com instalador sem assinatura digital. |
