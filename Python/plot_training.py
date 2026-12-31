"""Plot the BrotatoPPO_002 training curve from its TensorBoard event files.

Run from the repository root (needs matplotlib as well as requirements.txt):
    python Python/plot_training.py
"""
import glob

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
from tensorboard.backend.event_processing.event_accumulator import EventAccumulator

EVENTS = "results/BrotatoPPO_002/BrotatoAgent/events.out.tfevents.*"
OUTPUT = "docs/training_curve.png"
WINDOW = 15  # points in the centred moving average (one point = 5,000 steps)

LINE, INK, MUTED, GRID = "#257de0", "#191919", "#666666", "#e6e6e6"


def load(tag):
    """One (steps, values) pair per training session, in chronological order."""
    sessions = []
    for path in sorted(glob.glob(EVENTS)):
        events = EventAccumulator(path, size_guidance={"scalars": 0})
        events.Reload()
        if tag in events.Tags()["scalars"]:
            points = events.Scalars(tag)
            sessions.append((np.array([p.step for p in points]), np.array([p.value for p in points])))
    return sessions


def smooth(values):
    """Moving average that shrinks at the ends instead of padding."""
    half = WINDOW // 2
    return np.array([values[max(0, i - half):i + half + 1].mean() for i in range(len(values))])


# Sessions are never smoothed together: settings changed between some of them.
ERAS = [(0, 1.0375e6), (1.0375e6, 5.09e6), (5.09e6, 5.3e6)]

fig, axes = plt.subplots(2, 1, figsize=(10, 6.4), dpi=160, sharex=True)
for ax, tag, title in (
    (axes[0], "Environment/Cumulative Reward", "Mean reward per episode"),
    (axes[1], "Environment/Episode Length", "Mean episode length (decision steps, 50 per second)"),
):
    sessions = load(tag)
    steps = np.concatenate([s for s, _ in sessions])
    values = np.concatenate([v for _, v in sessions])
    order = np.argsort(steps)
    steps, values = steps[order], values[order]
    ax.plot(steps / 1e6, values, color=LINE, alpha=0.25, linewidth=0.8)
    for low, high in ERAS:
        mask = (steps >= low) & (steps < high)
        ax.plot(steps[mask] / 1e6, smooth(values[mask]), color=LINE, linewidth=2,
                solid_joinstyle="round", solid_capstyle="round")
    for x in (ERAS[0][1], ERAS[1][1]):
        ax.axvline(x / 1e6, color=MUTED, linewidth=1.2, linestyle=(0, (5, 3)), zorder=1)
    ax.set_title(title, loc="left", fontsize=11, color=INK)
    ax.grid(axis="y", color=GRID, linewidth=0.8)
    ax.set_axisbelow(True)
    ax.tick_params(colors=MUTED, length=0, labelsize=9)
    ax.yaxis.set_major_formatter(matplotlib.ticker.StrMethodFormatter("{x:,.0f}"))
    for side in ("top", "right", "left"):
        ax.spines[side].set_visible(False)
    ax.spines["bottom"].set_color(GRID)

top = axes[0].get_ylim()[1]
for x, align, dx, text in (
    (ERAS[0][1], "left", 0.04, "A  resumed: reward drops,\n     episode length does not"),
    (ERAS[1][1], "right", -0.04, "B  resumed: both jump\nwithin 50k steps"),
):
    axes[0].text(x / 1e6 + dx, top * 0.97, text, ha=align, va="top", fontsize=9, color=INK)
axes[1].set_xlabel("Training steps (millions)", fontsize=9, color=MUTED)
axes[1].set_xlim(0, 5.3)
fig.suptitle("BrotatoPPO_002 training", x=0.01, ha="left", fontsize=13, color=INK, weight="bold")
fig.tight_layout()
fig.savefig(OUTPUT, facecolor="white")
print("wrote", OUTPUT)
