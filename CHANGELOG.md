# Histórico de alterações do Nicho

## 1.0.1 — [versão 1.0.1](https://github.com/dev-davidandrade/nicho/releases/tag/v1.0.1)

### Correção dos ícones de jogos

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
