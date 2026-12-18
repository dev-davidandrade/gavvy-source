# Gavvy · desenvolvimento

Código privado do Gavvy para Windows, de David Daniel. O [repositório de distribuição](https://github.com/dev-davidandrade/gavvy) contém o manual e as versões públicas. Não inclua este código na distribuição.

## Compilar

Em Windows x64, abra o PowerShell na raiz do projeto. O compilador usado é o do .NET Framework 4.x. Para gerar apenas o executável, execute `.\build.ps1`. Feche a versão avulsa antes de substituir o executável em uso.

Para criar o instalador, instale o Inno Setup 6 com a tradução para português brasileiro e execute `.\instalador\build.ps1`. O script gera o binário em `instalador\bin`, executa os testes internos com dados temporários e compila o instalador em `dist`. A versão está em `instalador\Gavvy.iss`. Calcule um novo SHA-256 a cada compilação e valide o pacote antes de publicar.

## Edição da Microsoft Store

Executar `.\loja\build.ps1 -MakeAppx 'caminho\makeappx.exe'` com o SDK do Windows e PowerShell 7. O MSIX usa a identidade DavidDaniel.Gavvy, inicialização via StartupTask e atualizações da Store. O primeiro uso importa o perfil do Gavvy ou, se ausente, o do Nicho para LocalState. A compilação gera um pacote sem assinatura local. A validação de instalação pela Store é separada.

## Atualizações da série 1.2

A mudança de nome exige instalação manual uma vez. Conservar o certificado de produção original, cujo nome interno ainda menciona Nicho. A edição de desktop só importa o perfil antigo se não houver caixas.xml do Gavvy. Não oferecer o novo binário ao recuperador antigo.

Execute o build do instalador no PowerShell 7. Sem parâmetros, ele gera um instalador **TESTE** com uma chave RSA efêmera. Cada ensaio usa uma chave diferente. Não distribua esse instalador, não instale sobre o perfil diário e não use seus artefatos em releases.

Para uso local, execute `.\instalador\build.ps1 -Local`. O pacote **LOCAL** usa a chave de assinatura RSA de 3072 bits `Gavvy.Local.Updates.v1`, persistente e não exportável, do perfil atual no Windows. O pacote local e seus arquivos de atualização são exclusivos para desenvolvimento. Use o instalador público para migrar para a chave de produção.

Para produção, use uma chave RSA persistente de pelo menos 3072 bits no repositório de certificados pessoais do Windows. Guarde uma cópia recuperável protegida fora do computador de compilação. Registre a impressão digital do certificado e mantenha a mesma chave nas próximas versões. O recuperador contém apenas a chave pública. A troca de chave exige novo instalador. A assinatura do manifesto não substitui Authenticode.

Para criar a chave definitiva em uma sessão interativa do PowerShell 7 no Windows, executar `.\instalador\chave-producao.ps1`. Escolher uma pasta fora de qualquer repositório. A senha do PFX é solicitada localmente. Repetir a senha para validar uma assinatura feita com a chave recuperada em memória. Guardar o backup protegido separado da senha e nunca enviar ao GitHub. A execução seguinte reutiliza o mesmo certificado, se disponível.

Para testar pelo GitHub privado, executar `.\instalador\teste-atualizacoes.ps1 -GitHubPrivado`. Esse comando cria um rascunho no gavvy-source, envia apenas dois artefatos de ensaio, baixa os dois pela API autenticada, compara os hashes e testa a troca e a recuperação em um perfil isolado. Os testes locais sem o parâmetro continuam sem envio. O caminho público de descoberta da versão estável exige uma release publicada.

1. Sincronize as versões em `Atualizacoes.cs`, Inno Setup, termos, scripts e documentação. Execute os testes antes da distribuição.
2. Compile com `.\instalador\build.ps1 -Certificate $thumbprint -Notes $novidades`. Confira a versão, a chave pública em `instalador/bin/Trust.cs` e os hashes antes do envio.
3. Prepare um rascunho no GitHub com a tag exata `vX.Y.Z`. Além do instalador e do SHA-256, inclua **Gavvy.update** e **Gavvy.exe** da mesma compilação em `instalador/bin`. Teste a instalação e só então marque a release estável como mais recente.
4. Atualizações internas substituem somente `Gavvy.exe` e o manifesto. Mudanças no recuperador, integrações, dependências, chave ou instalador exigem migração manual. Para versões incompatíveis, não ofereça os dois arquivos de atualização direta. A versão exibida pelo Windows no desinstalador corresponde ao instalador original.

O manifesto UTF-8 usa linhas separadas por LF. A primeira linha contém a assinatura RSA PKCS#1 v1.5 com SHA-256 em Base64 sobre todos os bytes seguintes. As linhas restantes contêm versão, SHA-256 hexadecimal do executável e notas. O cliente verifica a assinatura antes de mostrar as notas e baixa apenas da tag dessa versão no repositório oficial.

O recuperador grava o estado da troca em `%LOCALAPPDATA%\Gavvy\Atualizacoes\pending` antes de substituir arquivos. Ele aguarda o sinal de prontidão da interface por até 90 segundos. Em caso de interrupção, a próxima abertura tenta reverter a operação. O perfil atual pode ser mantido em restaurações entre versões compatíveis. Uma falha de abertura reverte o perfil pelo backup. O processo auxiliar termina após a operação.

## Central do Gavvy

Execute `.\instalador\demo.ps1` a partir da raiz para compilar a demonstração em `dist`. Ela usa uma pasta temporária separada e termina quando a central é fechada. O parâmetro `--preview` no executável principal renderiza as telas com dados fictícios em TEMP.

## Componentes

- `Atualizacoes.cs` integra a agenda e os sinais de manutenção. `Updater.cs` implementa o download, a verificação e a recuperação.
- `Central.cs` implementa a janela principal, preferências de aparência, ícones e controles de gavetas.
- `Gavvy.cs` gerencia as janelas WPF, a configuração XML, a bandeja, os menus e a personalização.
- `Gaveta.cs` implementa geometria, animação, redimensionamento e cópia de atalhos.
- `Integracao.cs` trata início com o Windows, troca de foco e ordem dos itens.
- `instalador` contém o projeto Inno Setup, os termos e os testes de instalação.

## Validação

Execute o binário com `--test` e confira o código de saída. O código zero indica sucesso. Os testes exercitam armazenamento, migração, layout, menus, ordem, animações e aplicação em lote.

Use um perfil Windows de teste para os ensaios de instalação. Execute os scripts a partir da raiz do repositório.

- `instalador\teste-atualizacoes.ps1` cria versões isoladas com chave efêmera, testa adulteração, troca, falha de abertura, recuperação, atalhos e interrupção. Os arquivos de teste usam pastas próprias em TEMP e LOCALAPPDATA.
- `instalador\teste-integracao.ps1` exige um perfil de exemplo com caixas e atalhos válidos. Copia os dados para um perfil de teste, usa identificadores de integração alternativos, instala, atualiza e desinstala. Os dados temporários podem conter atalhos pessoais. Não os distribua.
- `instalador\teste-local.ps1` foi escrito para a migração do ambiente avulso. Requer o Gavvy aberto a partir da raiz do projeto, menu de contexto configurado e ausência de instalação anterior. Interrompe e reabre o processo e testa dois destinos. Não execute em uma instalação de uso diário.

Não versione executáveis, perfis de usuários, atalhos, registros de execução ou backups. Os termos de uso do produto compilado estão em [Termos.txt](instalador/Termos.txt).

© 2026 David Daniel. Todos os direitos reservados.
