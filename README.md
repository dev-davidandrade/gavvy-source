# Nicho · desenvolvimento

Código privado do Nicho para Windows, de David Daniel. O [repositório de distribuição](https://github.com/dev-davidandrade/nicho) contém o manual e as versões públicas. Não inclua este código na distribuição.

## Compilar

Em Windows x64, abra o PowerShell na raiz do projeto. O compilador usado é o do .NET Framework 4.x. Para gerar apenas o executável, execute `.\build.ps1`. Feche a versão avulsa antes de substituir o executável em uso.

Para criar o instalador, instale o Inno Setup 6 com a tradução para português brasileiro e execute `.\instalador\build.ps1`. O script gera o binário em `instalador\bin`, executa os testes internos com dados temporários e compila o instalador em `dist`. A versão está em `instalador\Nicho.iss`. Calcule um novo SHA-256 a cada compilação e valide o pacote antes de publicar.

## Componentes

- `Nicho.cs` gerencia as janelas WPF, a configuração XML, a bandeja, os menus e a personalização.
- `Gaveta.cs` implementa geometria, animação, redimensionamento e cópia de atalhos.
- `Integracao.cs` trata início com o Windows, troca de foco e ordem dos itens.
- `instalador` contém o projeto Inno Setup, os termos e os testes de instalação.

## Validação

Execute o binário com `--test` e confira o código de saída. O código zero indica sucesso. Os testes exercitam armazenamento, migração, layout, menus, ordem, animações e aplicação em lote.

Use um perfil Windows de teste para os ensaios de instalação. Execute os scripts a partir da raiz do repositório.

- `instalador\teste-integracao.ps1` exige um perfil de exemplo com caixas e atalhos válidos. Copia os dados para um perfil de teste, usa identificadores de integração alternativos, instala, atualiza e desinstala. Os dados temporários podem conter atalhos pessoais. Não os distribua.
- `instalador\teste-local.ps1` foi escrito para a migração do ambiente avulso. Requer o Nicho aberto a partir da raiz do projeto, menu de contexto configurado e ausência de instalação anterior. Interrompe e reabre o processo e testa dois destinos. Não execute em uma instalação de uso diário.

Não versione executáveis, perfis de usuários, atalhos, registros de execução ou backups. Os termos de uso do produto compilado estão em [Termos.txt](instalador/Termos.txt).

© 2026 David Daniel. Todos os direitos reservados.
