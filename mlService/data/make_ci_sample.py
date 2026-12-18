import pandas as pd

df = pd.read_csv("covtype.data", header=None)

# The real dataset has 55 columns: 54 features + label in the last one
assert df.shape[1] == 55, f"Expected 55 columns, got {df.shape[1]}: label is missing"
assert df.iloc[:, -1].between(1, 7).all(), "Last column is not a 1-7 cover type"

target = df.iloc[:, -1]
sample = pd.concat(
    [g.sample(min(len(g), 150), random_state=42) for _, g in df.groupby(target)]
)
sample = sample.sample(frac=1, random_state=42)  # shuffle

sample.to_csv("sample.csv", index=False, header=False)
print(sample.shape, sample.iloc[:, -1].value_counts().sort_index().to_dict())
