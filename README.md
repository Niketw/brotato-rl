# 🧠 Brotato-RL: A Brotato-Inspired Game with Reinforcement Learning

A small Unity wave-survival game inspired by *Brotato*, played by a neural network trained with **PPO** using **Unity ML-Agents**.

### ▶️ [Watch the agent play in your browser](https://niketw.github.io/brotato-rl/)

No install needed. The trained model runs locally in the page, on the CPU.

---

## 🎮 Controls

| Key | Action |
|---|---|
| **T** | Switch between the trained agent and keyboard play |
| **R** | Restart the run |
| **WASD** / arrow keys | Move (keyboard play only) |

The guns aim and fire on their own, so the only decision, for you or the agent, is where to move. The game restarts by itself after a death or after all 5 waves.

**The game:** 5 waves of about 30 seconds each, with a 5-second break in between. During a wave an enemy spawns every 0.5 seconds at a random position at least 4 units from the player. The player starts with 100 health and loses 5 for each enemy contact.

---

## 🤖 How the agent works

The agent picks an action at every physics step (50 times per second).

### Observations (95 values)

| Index | Value |
|---|---|
| 0–1 | Player position (x, y) |
| 2 | Player health / 100 |
| 3 | Wave number (1–5) |
| 4 | Time left in the wave / 30 |
| 5–94 | The 30 nearest enemies, closest first: position (x, y) and distance. Empty slots are (0, 0, 20). |

### Actions

One discrete branch with 9 choices: the 8 movement directions, or stand still.

### Rewards

| Reward | Value |
|---|---|
| Surviving | +0.02 per second |
| Moving sideways around the enemies | +0.4 × sideways speed, per second, when enemies are close enough to matter |
| Moving toward the enemies | −0.4 × approach speed, per second |
| Staying in a corner for over 2 seconds | A penalty that grows the longer it stays |
| Completing a wave | +1 for the first wave, rising by 0.5 per wave to +3 |
| Taking damage | −0.01 per health point |
| Dying | −5 |

"Toward" and "sideways" are measured against the combined direction of all enemies, with nearer enemies counting more. At the player's speed of 9 units per second, sideways movement can earn up to 3.6 per second, so it is by far the largest part of the total: the agent is mostly rewarded for circling the crowd.

> **Note:** two reward bugs were fixed after training, and the model was not retrained. In the training code in this repository, the wave reward was paid when a wave *started*, and the death penalty was never applied because the player was deactivated first. Rewards are not used when the trained model plays.

---

## 📈 Training

The model in the game is the last checkpoint of the `BrotatoPPO_002` run, at 5,215,826 steps.

| Setting | Value |
|---|---|
| Algorithm | PPO, plus a small curiosity reward (strength 0.05, γ 0.99) |
| Network | 2 hidden layers of 128 units, normalized observations |
| Batch size / buffer size | 2,048 / 20,480 |
| Learning rate | 2e-4, linear decay |
| Entropy bonus (β) / clip range (ε) | 0.01 / 0.15 |
| Discount (γ) / GAE λ | 0.995 / 0.98 |
| Epochs per update / time horizon | 5 / 500 |
| Step limit | 10 million (training was stopped at about 5.2 million) |

Full configuration: [config.yaml](config.yaml) and [results/BrotatoPPO_002/configuration.yaml](results/BrotatoPPO_002/configuration.yaml).

![Mean reward and mean episode length during training of BrotatoPPO_002](docs/training_curve.png)

The faint line is the raw TensorBoard data and the solid line is a moving average. This was not one uninterrupted experiment. Training was stopped and resumed several times, and the curve breaks at two of those points:

- **A (about 1.04M steps):** the reward drops while episode length stays the same, which suggests the reward settings changed.
- **B (about 5.1M steps):** reward and episode length both jump within 50,000 steps. The commit that added the final model also made the game easier (contact damage 20 → 5, enemy health 100 → 70). The repository does not record exactly when that changed, so this jump should not be read as learning alone.

Rewards are therefore only comparable within each section. Recreate the plot with `python Python/plot_training.py`.

---

## 🗂️ Project Structure

```text
Brotato-RL/
├── Assets/
│   ├── Scripts/              # Game and AI agent logic
│   ├── Prefabs/              # Enemy, gun, projectile, muzzle flash
│   ├── Scenes/               # Main game scene
│   ├── ML-Agents/Models/     # Trained model used in the game
│   ├── Editor/               # Web build script
│   └── WebGLTemplates/       # Web page around the game
├── Python/                   # Training plot and small helper scripts
├── results/                  # Training runs: checkpoints and TensorBoard logs
├── config.yaml               # PPO training configuration
├── README.md
└── requirements.txt          # Python dependencies for training
```

---

## 🚀 Getting Started

### Prerequisites

- Unity 6000.0.32f1 (with **Web Build Support** if you want to build the web version)
- Python 3.10.9 (only needed for training)
- [ML-Agents Toolkit](https://github.com/Unity-Technologies/ml-agents): Unity package 3.0.0, Python package `mlagents` 1.1.0

### Run it in Unity

```bash
git clone https://github.com/Niketw/brotato-rl.git
```

Open the project in Unity, open `Assets/Scenes/SampleScene.unity` and press Play.

### Train an agent

```bash
pip install -r requirements.txt --extra-index-url https://download.pytorch.org/whl/cu121
mlagents-learn config.yaml --run-id=MyRun
```

Before pressing Play, set **Behavior Type** to `Default` in the player's **Behavior Parameters** component. Models are saved under `results/<run id>/`. To use one in the game, copy the `.onnx` file into `Assets/ML-Agents/Models/`, assign it in **Behavior Parameters**, and set **Behavior Type** back to `Inference Only`.

### Build the web version

In Unity, choose **Build > Web (GitHub Pages)**. The result goes to `Build/Web`, which git ignores. The live page is served from the `gh-pages` branch, which holds only that folder's contents.

---

## 🤝 Contributing

Contributions, ideas, and feedback are welcome!  
Feel free to fork this repo and create a pull request.

---

## 📄 License

The code is licensed under the MIT License. See `LICENSE` for details. The third-party art and font listed below are not covered by it and keep their own terms.

---

## ✨ Credits

- Inspired by **Brotato** by Blobfish  
- Built with Unity, ML-Agents, and Python
- Character, enemy, weapon and floor sprites by **Rootbin** ([RGSMTHLS/brotatolike](https://github.com/RGSMTHLS/brotatolike)), from the "BROTATO in Unity" tutorial series
- Heart icon from [Vecteezy](https://www.vecteezy.com/png/19527058-an-8-bit-retro-styled-pixel-art-illustration-of-a-giant-heart)
- Font: [Press Start 2P](https://fonts.google.com/specimen/Press+Start+2P), SIL Open Font License

This is a fan-made project. It is not affiliated with or endorsed by Blobfish.
