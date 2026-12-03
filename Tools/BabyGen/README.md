# Baby body

`babygen.py` makes `Assets/Evolution/Resources/Art/Humans/Baby_M.bytes` and `Baby_F.bytes` from MakeHuman's base mesh,
its baby targets and its default skin weights (all CC0, https://github.com/makehumancommunity/makehuman).

    git clone --depth 1 https://github.com/makehumancommunity/makehuman /home/claude/makehumancommunity/makehuman
    python3 babygen.py out
    cp out/Baby_*.bytes ../../Assets/Evolution/Resources/Art/Humans/

The game fits the mesh to its own skeleton at run time (`Unity/BabyBody.cs`).
