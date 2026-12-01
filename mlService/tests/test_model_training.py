import os
from pathlib import Path
from unittest.mock import patch

import mlflow
import pandas as pd
import pytest
from sklearn.datasets import make_classification
from sklearn.ensemble import RandomForestClassifier
from sklearn.model_selection import train_test_split
from sklearn.neighbors import KNeighborsClassifier


@pytest.fixture
def data_sets():
    X, y = make_classification(
        n_samples=200, n_features=10, n_informative=5, n_classes=3, random_state=42
    )
    return X, y


@pytest.fixture(params=["knn", "rfc"])
def local_model(request):
    if request.param == "knn":
        return KNeighborsClassifier(n_neighbors=5, n_jobs=1)
    return RandomForestClassifier(
        n_estimators=50, max_depth=20, min_samples_leaf=5, n_jobs=1, random_state=42
    )


def test_KNN_parameters(local_model):
    params = local_model.get_params()
    if hasattr(local_model, "n_neighbors"):
        assert params.get("n_neighbors") == 5
    if hasattr(local_model, "n_jobs"):
        assert params.get("n_jobs") >= 1


def test_RFC_parameters(local_model):
    params = local_model.get_params()
    if hasattr(local_model, "n_estimators"):
        assert params.get("n_estimators") == 50
    if hasattr(local_model, "max_depth"):
        assert params.get("max_depth") == 20
    if hasattr(local_model, "min_samples_leaf"):
        assert params.get("min_samples_leaf") == 5
    if hasattr(local_model, "n_jobs"):
        assert params.get("n_jobs") >= 1
    if hasattr(local_model, "random_state"):
        assert params.get("random_state") == 42


def test_macro_f1_score_between_0_1(local_model, data_sets):
    from sklearn.metrics import f1_score

    X, y = data_sets
    local_model.fit(X, y)
    score = f1_score(y, local_model.predict(X), average="macro")
    assert 0 <= score <= 1


def test_model_fit_execution(local_model, data_sets):
    X, y = data_sets
    local_model.fit(X, y)
    assert len(local_model.predict(X)) == len(y)
