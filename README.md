# Pátio do Trecho

### Seu save. Sua estrada.

Editor de saves locais do **Euro Truck Simulator 2**, para **Windows 10 e 11**. Ajuste saldo, nível, habilidades e licenças ADR, com backup antes de cada edição.

## Baixar e instalar

### [↓ Baixar o instalador para Windows (.exe)](https://github.com/brunoawz14/Patio-do-trecho/releases/latest/download/Patio-do-Trecho-Setup.exe)

**Gratuito · Versão beta · Windows 10 e 11**

**Versão 0.6.2 beta.** O link acima baixa diretamente o instalador publicado no GitHub Releases. Você **não precisa baixar o código-fonte nem compilar** para usar o aplicativo.

[Ver a página de downloads e a versão portátil](https://github.com/brunoawz14/Patio-do-trecho/releases/latest)

> **Sobre os avisos de segurança:** a versão beta não possui assinatura digital. O navegador ou o Windows pode exibir um alerta. Confira a origem do arquivo antes de executar; se não tiver certeza, não prossiga.

[Visitar o site](https://patio-do-trecho.netlify.app/) · [Informar um problema](https://github.com/brunoawz14/Patio-do-trecho/issues)

---

## Como usar

1. Crie um save manual no ETS2 e **feche o jogo**.
2. Execute `Patio-do-Trecho-Setup.exe`, instale e abra o aplicativo.
3. Selecione seu save pelo perfil, nome e data. Para uma pasta personalizada, use **Abrir game.sii**.
4. Ajuste os campos desejados e clique em **Salvar alterações**.
5. Abra o ETS2 e carregue o mesmo slot.

### Posso desfazer uma edição?

Use **Restaurar backup** no mesmo slot. O backup com os bytes originais fica na pasta do save. A restauração também guarda uma cópia do estado substituído.

### Steam Cloud e mods

- O aplicativo detecta perfis locais na pasta Documentos. Para Steam Cloud, faça uma cópia local antes de editar.
- O cálculo de nível usa a curva do jogo base. Mods de progressão podem mostrar outro nível para o mesmo XP.
- Ferramenta destinada a saves locais de jogo solo.

## Apoie o projeto

O Pátio do Trecho é um projeto independente de **Bruno Anjos**. Você pode apoiar pelo botão **Apoiar via Pix**, dentro do aplicativo, com um valor livre.

<details>
<summary><strong>Para desenvolvedores: compilação e detalhes técnicos</strong></summary>

### Compilar

Requer o ambiente de compilação do projeto para .NET Framework 4.8 no Windows. No PowerShell, dentro da pasta `Codigo-Fonte`:

```powershell
.\Build.ps1
```

O script gera o editor portátil e o instalador na subpasta `dist`. A instalação é por usuário, sem privilégios de administrador. A remoção está disponível em Aplicativos instalados no Windows.

### Formatos de save

O editor lê SiiNunit, BSII 1 a 3 e ScsC com conteúdo nesses formatos. A edição é gravada como SiiNunit, mantendo backup do arquivo original. Consulte também `REVISAO.md` para o fluxo de gravação e os limites do beta.

### Configuração do Pix em compilações próprias

A chave pública do projeto é definida em `Brand.cs`. Para usar outra chave, passe um arquivo UTF-8 com `-PixKeyFile`. O QR só aparece se a chave ativa corresponder à registrada em `PixQrKey.txt`.

### Referências técnicas

- [TS SE Tool v0.3.11.0](https://github.com/LIPtoH/TS-SE-Tool/releases): referência de funcionalidades.
- [scs_tools](https://github.com/Wilps93/scs_tools/blob/main/FORMAT.md#9-sii-unit-files) e [ets2-decrypt](https://github.com/avoinescu/ets2-decrypt): documentação dos formatos de save.
- [Ets2SaveEditor](https://github.com/Inliang/Ets2SaveEditor): referência para o cálculo de XP e níveis.

</details>

---

Projeto independente, sem vínculo oficial com a SCS Software. Euro Truck Simulator 2 é um produto da SCS Software.
