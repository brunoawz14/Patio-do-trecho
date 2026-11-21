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

| Ponto | Consequência |
| --- | --- |
| Conversão de ScsC/BSII para SiiNunit | A reabertura pelo editor verifica os campos gravados. A aceitação do save convertido também precisa ser verificada dentro do ETS2 com os mods ativos. |
| Validação dos campos | O leitor espera uma unidade `economy` única e os campos mapeados presentes. Builds ou mods com um esquema diferente podem ser rejeitados. |
| Restauração na interface | A interface precisa conseguir abrir o slot atual antes de oferecer restauração. Se o arquivo atual estiver ilegível, a recuperação exige usar o arquivo de backup diretamente fora do editor. |
| Steam Cloud | A detecção automática cobre perfis locais. Faça o primeiro teste em um save local. |
| Instalador | Beta para Windows com instalador sem assinatura digital. |
