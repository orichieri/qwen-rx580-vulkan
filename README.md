<p align="center"><img src="assets/readme-mark.svg" width="120" alt="Qwen3.5 9B na Radeon RX 580"></p>

<h1 align="center">Qwen3.5 9B na Radeon RX 580</h1>

<p align="center"><b>Rode um modelo de 9 bilhões de parâmetros na sua RX 580.</b><br>Guia para Windows 11 com llama.cpp, testes reproduzíveis em Vulkan e integração experimental com OpenCode no T3 Code.</p>

<p align="center">
  <a href="https://github.com/orichieri/qwen-rx580-vulkan/stargazers"><img src="https://img.shields.io/github/stars/orichieri/qwen-rx580-vulkan?style=for-the-badge&amp;logo=github&amp;color=BD3F38" alt="Estrelas"></a>
  <a href="https://github.com/orichieri/qwen-rx580-vulkan/commits/main/"><img src="https://img.shields.io/github/last-commit/orichieri/qwen-rx580-vulkan?style=for-the-badge&amp;label=Atualiza%C3%A7%C3%A3o&amp;color=BD3F38" alt="Último commit"></a>
</p>
<p align="center"><img src="https://img.shields.io/badge/RX%20580%202048SP-BD3F38?style=flat-square" alt="RX 580 2048SP"> <img src="https://img.shields.io/badge/8%20GB%20VRAM-40516B?style=flat-square" alt="8 GB VRAM"> <img src="https://img.shields.io/badge/Vulkan-40516B?style=flat-square" alt="Vulkan"> <img src="https://img.shields.io/badge/Q4__K__M-40516B?style=flat-square" alt="Q4_K_M"> <img src="https://img.shields.io/badge/MIT-40516B?style=flat-square" alt="MIT"></p>

<p align="center"><b><a href="#início-rápido">Início rápido</a></b> · <a href="#como-escolher-os-parâmetros">Benchmark</a> · <a href="#painel-opcional-para-windows">Painel</a> · <a href="#t3-code-e-opencode-267">OpenCode</a> · <a href="#licença">Licença</a></p>

---

> [!NOTE]
> Na RX 580 2048SP de 8 GB testada, a melhor configuração atingiu **102,15 tokens/s de entrada** e **15,67 tokens/s de geração**. Placas de 4 GB e outros drivers podem exigir ajustes.

## Início rápido

1. Baixe o [llama.cpp b13721 para Windows x64 Vulkan](https://github.com/ggml-org/llama.cpp/releases/tag/b13721). Extraia o ZIP em `llama` com as DLLs ao lado de `llama-server.exe`.
2. Baixe [Qwen3.5-9B-Q4_K_M.gguf](https://huggingface.co/unsloth/Qwen3.5-9B-GGUF/blob/main/Qwen3.5-9B-Q4_K_M.gguf) na raiz do projeto. O arquivo tem 5,68 GB. SHA-256 esperado `03b74727a860a56338e042c4420bb3f04b2fec5734175f4cb9fa853daf52b7e8`.
3. Em PowerShell, na raiz do projeto, confira a GPU e execute o servidor.

```powershell
Get-FileHash .\Qwen3.5-9B-Q4_K_M.gguf
.\llama\llama-server.exe --list-devices
.\llama\llama-server.exe -m Qwen3.5-9B-Q4_K_M.gguf --alias qwen-local --host 127.0.0.1 --port 18089 --cors-origins localhost -ngl 99 -c 16384 -b 2048 -ub 512 -t 12 -fa on -np 1 --jinja --metrics --offline --reasoning-budget 0
```

A API local fica em `http://127.0.0.1:18089/v1`. Use Ctrl+C para parar. Com pouca VRAM livre, tente `-c 8192 -b 512 -ub 128`. Ajuste o limite de contexto no cliente também. Os serviços não têm autenticação. Mantenha-os restritos ao computador local.

## Como escolher os parâmetros

Feche o servidor e jogos antes de rodar `.\benchmark.ps1`. O script chama llama-bench com 512 tokens de entrada, 16 de geração e duas repetições por configuração. Demora alguns minutos. Para usar arquivos existentes, passe `-LlamaDir` e `-Model` com os respectivos caminhos.

Medições em uma RX 580 2048SP 8 GB, Xeon E5-2676 v3, 32 GB DDR4-1866, Windows 11 e Vulkan. Valores em tokens por segundo.

| Batch | Microbatch | Threads | Flash Attention | Entrada | Geração |
|---:|---:|---:|---|---:|---:|
|512|128|12|auto|90,80|15,60|
|1024|256|12|on|97,89|15,61|
|2048|512|12|on|102,15|15,67|
|1024|256|8|off|98,77|15,52|
|1024|256|6|on|97,59|15,57|

O melhor conjunto aumentou a leitura em 12,5% sobre o primeiro. A geração mudou pouco. O teste varia vários parâmetros juntos e não isola o efeito de cada um. Prompts grandes podem ter desempenho menor.

## Painel opcional para Windows

Feche o servidor manual. Com o compilador do .NET Framework 4.x de 64 bits instalado, execute:

```powershell
.\build.ps1
.\IA-Local.exe start
```

Use `stop` para desligar o servidor, `game` para fechar também o painel e nenhum argumento para abrir o painel. O X minimiza para a bandeja. O desligamento por ociosidade usa as métricas do servidor e aguarda 15 minutos. O botão de desligamento manual interrompe solicitações. Não execute mais de uma cópia. O painel procura processos pelo caminho do executável. Os indicadores de VRAM pressupõem uma placa de 8 GB.

## T3 Code e OpenCode 2.6.7

O painel inicia uma ponte local na porta 18090. No T3, adicione duas instâncias OpenCode com a variável de ambiente `OPENCODE_CONFIG_CONTENT` de cada uma preenchida com o JSON correspondente de [profiles](profiles). Use o modo padrão e selecione o modelo local. Preserve suas configurações privadas. Em outras versões do OpenCode confira a compatibilidade do esquema.

- Rápido oferece somente read e edit ao modelo. A ponte reduz a seção Code Mode quando reconhece os marcadores da versão testada. Essa heurística pode omitir instruções personalizadas entre marcadores. Revise Ponte.cs antes de usar. Se tiver instruções próprias ou precisar de ferramentas adicionais, use Completo.
- Completo encaminha as mensagens e ferramentas originais. A ponte aceita apenas POST de chat completions sem Origin. Para outros endpoints use a API direta.
- O filtro não é uma barreira de segurança. Mantenha as permissões e aprovações do cliente. A porta direta 18089 não usa o filtro. Os logs locais podem incluir metadados e nomes de ferramentas. Não compartilhe logs sem revisão.

### Teste de contexto no T3

Em duas conversas normais novas, com o modelo já carregado e a mesma pergunta de aritmética, a redução do catálogo no Rápido diminuiu a entrada de 5.406 para 4.043 tokens e o tempo até a resposta completa de 88,84 para 61,32 s. Uma continuação levou 3,83 s com reaproveitamento de contexto. Uma medição por cenário. O ganho de 31% é específico desse teste de contexto e não deve ser somado ao do benchmark. Não houve teste de qualidade em projetos complexos.

Para contribuir, informe GPU exata, VRAM, driver, CPU, versão do llama.cpp, quantização e as cinco linhas de resultados. Remova caminhos pessoais, tokens e nomes de projetos.

## Licença

[MIT](LICENSE) para o código e a documentação deste projeto. Modelo, llama.cpp, OpenCode e T3 Code são distribuídos separadamente com suas próprias licenças.
