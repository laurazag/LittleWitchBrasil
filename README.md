# Little Witch Brasil — Português (Brasil)

Tradução comunitária para **Little Witch in the Woods, Steam/Windows 7.5.0.0**. Versão do plugin: **0.1.0**.

Inclui textos e diálogos em português, acentos, a opção **Português (Brasil)** no seletor nativo e a abertura da Little Witch Brasil. English permanece disponível. As traduções e fontes são carregadas em memória; o plugin não substitui os arquivos originais do jogo.

## Instalação pelo Thunderstore Mod Manager

1. Se usava a tradução manual antiga, restaure os arquivos originais usando o restaurador daquela instalação antes de continuar. Guarde seus backups. O plugin detecta o bundle da tradução manual e se recusa a misturar as duas instalações.
2. Escolha Little Witch in the Woods no gerenciador e instale este pacote. A dependência **BepInExPack 5.4.2305** deve ser instalada junto.
3. Inicie pelo botão **Modded** do gerenciador.
4. Nas configurações do jogo, selecione **Português (Brasil)** e reinicie pelo mesmo perfil modificado.

Para voltar ao inglês, selecione **English** e reinicie. Para remover o plugin, desative ou desinstale este pacote no gerenciador. Selecione English antes de remover para evitar deixar uma preferência de idioma indisponível.

## Instalação manual

Instale separadamente o [BepInEx 5 para Unity Mono / Windows x64](https://github.com/BepInEx/BepInEx/releases). Com o jogo fechado, extraia a pasta `BepInEx` deste pacote na pasta do jogo, mesclando as pastas. O arquivo deve ficar em `BepInEx/plugins/LittleWitchBrasil/LittleWitchBrasil.Translation.dll`. Abra pela Steam. Não é necessário executar instalador CMD.

O jogo usa as setas e Z para navegar e confirmar. A abertura da comunidade pode ser pulada com Z, Espaço, Enter, Esc ou A no controle; cada abertura recebe seu próprio toque.

## Compatibilidade e testes

- Requer a edição Steam para Windows, Unity Mono, jogo 7.5.0.0. Outras builds podem exigir atualização dos dados e fontes.
- Testados: PT-BR → English → PT-BR com reinício, acentos, abertura e pulo com Z, diálogos e missões em um save existente.
- Conferência automática: 8.755 textos em 25 tabelas, inglês preservado, 48.702 campos de diálogo e sete fontes com os acentos previstos.
- Primeira edição do plugin: esses testes não cobrem todas as cenas e missões do jogo. Foram observados erros de material do TextMeshPro no encerramento do jogo de teste; a causa ainda precisa ser investigada.
- O mod co-op é separado e não é requisito para esta tradução.

## Código e créditos

Código e instruções de compilação: [LittleWitchBrasil](https://github.com/laurazag/LittleWitchBrasil). Veja [BUILDING.md](BUILDING.md) para compilar usando sua instalação do jogo e os dados incluídos.

Projeto de tradução da comunidade **Little Witch Brasil**, mantido por **laurazag**. Little Witch in the Woods e os recursos originais pertencem aos respectivos titulares. BepInEx, Harmony e TextMeshPro são projetos separados. Este pacote não inclui o carregador BepInEx nem assemblies do jogo.
