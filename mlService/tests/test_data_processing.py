# focus on data loading, validation, missing value check, stratification and scaling
from pathlib import Path

import numpy as np
import pandas as pd
import pytest
from sklearn.datasets import make_classification
from sklearn.model_selection import train_test_split


@pytest.fixture
def df():
    rng = np.random.default_rng(42)
    n = 700

    numeric = rng.integers(0, 1000, size=(n, 10))
    wilderness = np.eye(4, dtype=int)[rng.integers(0, 4, n)]  # one 1 per row
    soil = np.eye(40, dtype=int)[rng.integers(0, 40, n)]  # one 1 per row
    target = rng.permutation(np.arange(n) % 7 + 1)  # labels 1..7

    return pd.DataFrame(np.column_stack([numeric, wilderness, soil, target]))


def test_54_values_per_row(df):
    assert df.shape[1] == 55


def test_no_missing_values(df):
    assert not df.isna().any().any()


def test_result_between_1_and_7(df):
    target_column = df.iloc[:, -1]
    assert target_column.min() >= 1
    assert target_column.max() <= 7


def test_wilderness_area_binary(df):
    wilderness_df = df.iloc[:, 10:14]
    assert wilderness_df.isin([0, 1]).all().all()

    row_sums = wilderness_df.sum(axis=1)
    assert (row_sums == 1).all()


def test_soiltype_bineary(df):
    soiltype_df = df.iloc[:, 14:54]
    assert soiltype_df.isin([0, 1]).all().all()

    row_sums = soiltype_df.sum(axis=1)
    assert (row_sums == 1).all()


def test_train_test_split_80_20(df):
    X = df.iloc[:, :-1]
    y = df.iloc[:, -1]

    X_train, X_test, y_train, y_test = train_test_split(
        X, y, test_size=0.2, random_state=42, stratify=y
    )

    total_rows = X.shape[0]

    # rounding tolerance +-1
    assert abs(len(X_train) - (total_rows * 0.8)) <= 1
    assert abs(len(X_test) - (total_rows * 0.2)) <= 1
    assert abs(len(y_train) - (total_rows * 0.8)) <= 1
    assert abs(len(y_test) - (total_rows * 0.2)) <= 1
