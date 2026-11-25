# Pátio do Trecho 0.6.2

Editor local de saves do Euro Truck Simulator 2 para Windows 10/11 com .NET Framework 4.8.

Versão de teste. O instalador ainda está sem assinatura digital.

## Usar

1. Crie um save manual no ETS2 e feche o jogo.
2. Abra `Patio-do-Trecho.exe` para testar direto ou execute `Patio-do-Trecho-Setup.exe` para instalar e abrir pelo menu Iniciar.
3. Selecione um save na lista. Para uma pasta personalizada, use **Abrir game.sii**.
4. Edite o saldo, o nível, as habilidades e as classes ADR. Use as estrelas para selecionar um nível de habilidade de 1 a 6 ou ative cada licença pela estrela correspondente. Clique em **Salvar alterações**.
5. Abra o ETS2 e carregue o mesmo slot.

O app começa com o tema escolhido no Windows. Use **Modo escuro** ou **Modo claro** para alternar durante o uso. A lista mostra o perfil, o nome do save, a data e o horário. Quando o jogo não dá nome ao save, aparece o tipo de slot. Passe o mouse sobre a identificação para ver o caminho do arquivo. O fluxo de gravação e os limites do beta estão em **REVISAO.md**.

O Pátio do Trecho detecta perfis locais na pasta Documentos. Para perfis da Steam Cloud, faça uma cópia local antes de editar. O cálculo de nível usa a curva do jogo base. Mods que alteram a curva podem exibir outro nível para o mesmo XP.

O editor lê SiiNunit, BSII 1 a 3 e ScsC com conteúdo nesses formatos. A edição é gravada como SiiNunit e deixa um backup com os bytes originais na pasta do slot. Use **Restaurar backup** para reverter. A restauração também guarda uma cópia do estado substituído.

## Compilar

No PowerShell, rode `.\Build.ps1` na pasta do código. O script gera o editor portátil e o instalador na subpasta `dist`. A instalação é por usuário, sem privilégios de administrador. A remoção está disponível em Aplicativos instalados no Windows.

O botão **Apoiar via Pix** mostra um QR Pix de valor livre e permite copiar a chave pública do projeto definida em `Brand.cs`. Para usar outra chave em uma compilação, passe um arquivo de texto UTF-8 com `-PixKeyFile`. O QR só aparece se a chave ativa corresponder à chave registrada em `PixQrKey.txt`.

## Referências técnicas

- [TS SE Tool v0.3.11.0](https://github.com/LIPtoH/TS-SE-Tool/releases), referência de funcionalidades.
- [scs_tools](https://github.com/Wilps93/scs_tools/blob/main/FORMAT.md#9-sii-unit-files) e [ets2-decrypt](https://github.com/avoinescu/ets2-decrypt), documentação dos formatos dos saves.
- [Ets2SaveEditor](https://github.com/Inliang/Ets2SaveEditor), referência para o cálculo de XP e níveis.

Ferramenta independente para saves locais de jogo solo. Euro Truck Simulator 2 é um produto da SCS Software.
