# Histórico de alterações do Nicho

## 1.1.0 — Central do Nicho, atualizações e recuperação

- Cantos arredondados na central e o mesmo ícone da bandeja no cabeçalho.
- Central de gavetas pelo ícone da bandeja, temas claro e escuro, ícones coloridos e ações de visibilidade e trava.
- Repetir consultas interrompidas ao GitHub e distinguir problemas de rede de uma recuperação pendente.
- Consulta mensal opcional ao GitHub, verificação manual e confirmação antes da troca.
- Validação de manifesto assinado e do SHA-256 do aplicativo.
- Recuperador independente, backups locais, restauração do perfil e reversão após falhas.

## 1.0.3 — [versão 1.0.3](https://github.com/dev-davidandrade/nicho/releases/tag/v1.0.3)

O Nicho preserva as posições salvas ao iniciar com outra resolução ou desconectar um monitor. As gavetas que ficam fora da tela são ajustadas temporariamente e voltam ao lugar quando a área de trabalho original retorna. Arrastar uma gaveta ou usar “Trazer caixas ao monitor principal” continua salvando a nova posição.

## 1.0.2 — [versão 1.0.2](https://github.com/dev-davidandrade/nicho/releases/tag/v1.0.2)

### Novo recurso — abertura e fechamento por clique

Em **Personalizar → Interação**, escolha **Somente clique no título**. Um clique abre e o próximo recolhe. A gaveta permanece no estado escolhido quando o ponteiro sai ou o usuário clica fora dela. A trava de posição permite o clique e impede o arraste. Nas gavetas destravadas, mover o título preserva o estado aberto ou fechado.

O seletor substitui **Recolher ao sair** e mantém os modos **Ao passar o mouse** e **Sempre aberta**. A escolha é individual, pode ser aplicada em lote e é salva no perfil. No modo por clique, as gavetas iniciam recolhidas.

Os testes internos cobriram os três tipos de expansão, a trava de posição, o arraste, a alternância por clique, os modos anteriores e o salvamento em lote. O instalador local preservou o perfil e as integrações do Windows.

SHA-256 de `Nicho-Setup-1.0.2.exe` — `798a2e26d4da04e814cea3ec3021a201b0e8db47f1c77371a796f067c48df7c7`.

## 1.0.1 — [versão 1.0.1](https://github.com/dev-davidandrade/nicho/releases/tag/v1.0.1)

### Correção de ícones de atalhos `.url`

O Nicho agora lê o ícone indicado pelo próprio atalho de internet (`.url`) quando o Windows fornece uma imagem genérica. Se o arquivo ainda não estiver disponível, o Nicho tenta novamente após a chegada de um dispositivo e, como alternativa, a cada 30 segundos. Apenas as origens pendentes são consultadas. As tentativas param quando todas são resolvidas.

### Diagnóstico e testes

- No caso do Zenless Zone Zero, o Windows já registrava o volume 17 segundos antes do início do Nicho. A consulta ao atalho devolveu um globo azul, enquanto a leitura direta do executável devolveu o ícone correto. Não foi comprovado atraso de montagem do VHDX.
- A prévia da gaveta mostrou o ícone correto. Os três atalhos de internet da gaveta foram resolvidos, sem pendências.
- O teste de disponibilidade tardia simulou a chegada de um dispositivo e verificou a recuperação do ícone e a reutilização da imagem em memória.
- A atualização local preservou o arquivo de configuração, o início automático e a integração com o menu do desktop.

### Validação da versão

- Após uma reinicialização, o Nicho iniciou automaticamente. A prévia da gaveta com o VHDX disponível mostrou o ícone correto.
- Sem o evento de dispositivo, o teste isolado recuperou o ícone em 30,1 segundos e encerrou as tentativas.
- Se houver nova compilação, recalcular o SHA-256. O instalador local testado foi `Nicho-Setup-1.0.1.exe`, com SHA-256 `61673c7448fb5ceb44b3489901d0f0c713c04763571bb956dabc5ed0d82777ed`.

## 1.0.0 — publicada

[Primeira versão pública para Windows](https://github.com/dev-davidandrade/nicho/releases/tag/v1.0.0).
