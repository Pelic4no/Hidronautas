<div align="center">

<img src="Assets/Resources/UISprites/fundo_menu.png" alt="HIDRONAUTAS" width="100%"/>

# 🌊 HIDRONAUTAS

**Jogo digital educativo e acessível sobre água e sustentabilidade**
desenvolvido para alunos com deficiência intelectual da **ASSARTE**

[![Unity](https://img.shields.io/badge/Unity-6000.4-000000?logo=unity&logoColor=white)](https://unity.com/)
[![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![Plataforma](https://img.shields.io/badge/Plataforma-Windows-0078D6?logo=windows&logoColor=white)](#-como-jogar)
[![Licença](https://img.shields.io/badge/Uso-Educacional-lightgrey)](#-licença-e-créditos)

[Como jogar](#-como-jogar) •
[Sobre o projeto](#-sobre-o-projeto) •
[Funcionalidades](#-funcionalidades) •
[Estrutura](#-estrutura-do-projeto) •
[Desenvolvimento](#-desenvolvimento)

</div>

---

## 🎮 Sobre o projeto

**HIDRONAUTAS** é um jogo digital educativo criado em parceria com a **ASSARTE**, instituição que atende pessoas com deficiência intelectual. O jogo ensina, de forma lúdica e acessível, os **estados físicos da água** e **práticas sustentáveis** de uso dos recursos hídricos.

Cada tela foi pensada para o público-alvo: botões grandes e autoexplicativos, alto contraste, narração por voz, cursor destacado e nenhuma penalidade que frustre o aprendizado.

## ✨ Funcionalidades

- 🧩 **3 fases jogáveis**
  - **Fase 1** — Ligar as imagens iguais (associar os estados da água aos seus exemplos: gelo/neve, água/rio, vapor/nuvem).
  - **Fase 2** — Separar imagens **sustentáveis** e **não sustentáveis** por arrasto.
  - **Fase 3** — Quiz de múltipla escolha em 3 subfases.
- 🎬 **Vídeo explicativo** antes de cada fase, com quadro dedicado (play + fechar).
- 💡 **Dica inteligente** — nunca repete algo que o jogador já resolveu; disponível o tempo todo.
- ⭐ **Sistema de pontuação** por tempo e estrelas, com penalidade leve por erros.
- ♿ **Acessibilidade** — narração de voz ao passar o cursor, tooltips com o nome de cada botão, alto contraste, textos com contorno e cursor customizado ampliado.
- 😴 **Detecção de inatividade (AFK)** — após tempo parado, pergunta se o jogador ainda está lá antes de voltar ao menu.
- 👩‍🏫 **Modo Professor** — área protegida por senha com **relatório de desempenho** por aluno (fases concluídas, estrelas, tempo, erros e uso de dica por fase), com rolagem para turmas grandes.

## 🕹️ Como jogar

Não é necessário ter o Unity instalado — baixe o jogo pronto:

1. Acesse a aba **[Releases](../../releases)** deste repositório.
2. Baixe o `.zip` da versão mais recente.
3. Extraia a pasta **inteira** em qualquer lugar do computador (Windows).
4. Dê dois cliques em `MissaoSustentavel.exe` dentro da pasta extraída.

> ⚠️ Mantenha todos os arquivos da pasta juntos — o executável depende dos arquivos ao seu lado (`_Data`, `.dll` etc.) para funcionar.

## 🛠️ Desenvolvimento

Pré-requisitos: [Unity Hub](https://unity.com/download) com a versão **6000.4.0f1** (ou compatível) instalada.

```bash
git clone https://github.com/Pelic4no/Hidronautas.git
```

Abra a pasta do projeto pelo Unity Hub e rode a cena `MainMenu` (`Assets/Scenes/MainMenu.unity`).

A maior parte da interface é montada **em runtime por código** (não só na cena), então praticamente todo o comportamento do jogo está nos scripts em `Assets/Scripts/`.

### Estrutura do projeto

```
Assets/
├── Scenes/              # Cenas: MainMenu, NameInput, Phase1-3, Result...
├── Scripts/
│   ├── Managers/         # GameManager, AudioManager, ScoreManager
│   ├── Phases/           # Lógica de cada fase (Phase1/2/3Manager)
│   ├── UI/               # HUD, telas, componentes de UI reutilizáveis
│   └── Accessibility/    # Narração e acessibilidade
├── Resources/            # Sprites, vídeos e áudios carregados em runtime
└── Editor/               # Script que monta as cenas (menu HIDRONAUTAS no Editor)
```

### Stack

- **Motor:** Unity 6000.4 (Universal Render Pipeline)
- **Linguagem:** C#
- **UI:** uGUI + TextMesh Pro
- **Vídeo:** Unity VideoPlayer

## 📋 Requisitos do produto

A especificação completa de requisitos (metodologia, casos de uso, prototipação de telas e avaliação de qualidade segundo a ABNT NBR ISO/IEC 25010) está documentada separadamente para a disciplina de Engenharia de Software.

## 🤝 Licença e créditos

Projeto desenvolvido para fins **educacionais**, em parceria com a **ASSARTE**. Os assets visuais e sonoros integram o material pedagógico do projeto.

---

<div align="center">
Feito com 💙 para tornar o aprendizado mais acessível.
</div>
