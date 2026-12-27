using System;
using System.Collections.Generic;
using Godot;
using Lgp.Core.Commands;
using Lgp.Game.Shell;

namespace Lgp.Game.Match.Ui;

/// <summary>
/// Uma coluna que se mantém atual sem ser refeita a cada dia. Refazer os botões no meio de um clique
/// faria o clique se perder.
/// </summary>
/// <remarks>
/// <see cref="StructureKey"/> diz quais linhas existem: só quando ela muda a coluna é reconstruída.
/// No resto do tempo só rodam as atualizações registradas com <see cref="Bind"/>.
/// </remarks>
public abstract partial class LivePanel(MatchRoot match) : VBoxContainer
{
    private readonly List<Action> _updates = [];
    private string? _structure;

    protected MatchRoot Match { get; } = match;

    public override void _Ready() => Match.Changed += Refresh;

    /// <summary>Identifica o conjunto de linhas que a coluna deve ter agora.</summary>
    protected abstract string StructureKey();

    /// <summary>Cria as linhas. Chamado com a coluna vazia.</summary>
    protected abstract void Build();

    /// <summary>Registra uma atualização e a executa na hora.</summary>
    protected void Bind(Action update)
    {
        _updates.Add(update);
        update();
    }

    protected Label LiveText(Func<string> text, Color? color = null)
    {
        Label label = Widgets.Text(color: color);
        Bind(() => label.Text = text());
        return label;
    }

    /// <summary>Um botão que dá uma ordem, e que se desliga dizendo por quê quando ela não é possível.</summary>
    protected Button CommandButton(string text, Func<Command> command, string tooltip = "")
    {
        Button button = Widgets.Button(text, () => Match.Issue(command()));
        Bind(() =>
        {
            RejectionReason? refusal = Match.Refusal(command());
            button.Disabled = refusal is not null;
            button.TooltipText = refusal is RejectionReason reason
                ? $"{tooltip}\n{Texts.Of(reason)}".Trim()
                : tooltip;
        });
        return button;
    }

    private void Refresh()
    {
        string structure = StructureKey();
        if (structure == _structure)
        {
            foreach (Action update in _updates)
            {
                update();
            }

            return;
        }

        _structure = structure;
        _updates.Clear();
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        Build();
    }
}
