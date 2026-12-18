import gc
import os
from pathlib import Path

import mlflow
import mlflow.sklearn
import pandas as pd
from lightgbm import LGBMClassifier
from pandas import DataFrame
from sklearn.base import BaseEstimator
from sklearn.ensemble import ExtraTreesClassifier, RandomForestClassifier
from sklearn.metrics import accuracy_score, f1_score
from sklearn.model_selection import train_test_split
from sklearn.neighbors import KNeighborsClassifier
from sklearn.pipeline import Pipeline
from sklearn.preprocessing import StandardScaler


def configure_mlFlow():
    mlflow.set_tracking_uri(os.getenv("MLFLOW_TRACKING_URI", "http://127.0.0.1:5001"))
    mlflow.set_experiment("coverType-classifier")


def process_data(data: DataFrame):
    X = data.iloc[:, :-1].astype("float32")
    y = data.iloc[:, -1]

    X_train, X_test, y_train, y_test = train_test_split(
        X, y, test_size=0.2, random_state=42, stratify=y
    )

    KNN_TRAIN_SIZE = int(os.getenv("KNN_TRAIN_SIZE", "30000"))
    train_size = min(KNN_TRAIN_SIZE, len(X) - 1)

    X_train_knn, _, y_train_knn, _ = train_test_split(
        X_train, y_train, train_size=train_size, random_state=42, stratify=y_train
    )
    return {
        "X_train": X_train,
        "y_train": y_train,
        "X_test": X_test,
        "y_test": y_test,
        "X_train_knn": X_train_knn,
        "y_train_knn": y_train_knn,
    }


def train_model(name: str, model: BaseEstimator, use_knn_subset: bool, d):
    if use_knn_subset:
        X_tr, y_tr = d["X_train_knn"], d["y_train_knn"]
    else:
        X_tr, y_tr = d["X_train"], d["y_train"]

    X_te = d["X_test"]

    if name.__contains__("Class"):
        trusted_types = ["sklearn.tree._tree.Tree"]
    elif name.__contains__("LGBM"):
        trusted_types = [
            "collections.OrderedDict",
            "lightgbm.basic.Booster",
            "lightgbm.sklearn.LGBMClassifier",
        ]
    else:
        trusted_types = None

    with mlflow.start_run(run_name=name):
        model.fit(X_tr, y_tr)
        predictions = model.predict(X_te)

        macro_f1 = f1_score(d["y_test"], predictions, average="macro")
        acc = accuracy_score(d["y_test"], predictions)

        params = model.get_params()
        for param_name, param_value in params.items():
            if param_value is not None:
                mlflow.log_param(param_name, param_value)

        mlflow.log_metric("accuracy", acc)
        mlflow.log_metric("macro_f1", macro_f1)

        mlflow.sklearn.log_model(
            sk_model=model,
            name=name,
            registered_model_name="cover-classifier",
            skops_trusted_types=trusted_types,
        )

        del model
        gc.collect()


def main():
    configure_mlFlow()
    base_dir = Path(__file__).resolve().parent.parent
    input_file = base_dir / "data" / "covtype.data"

    DATA_PATH = Path(os.getenv("TRAIN_DATA_PATH", input_file))
    print(f"Training on: {DATA_PATH}")

    if not DATA_PATH.exists():
        raise FileNotFoundError(
            f"The file {DATA_PATH} has not been found. "
            "Locally, run `dvc pull`; in CI, check TRAIN_DATA_PATH."
        )

    df = pd.read_csv(DATA_PATH, header=None)

    d = process_data(df)

    models = [
        (
            "KNN",
            Pipeline(
                [
                    ("scaler", StandardScaler()),
                    (
                        "clf",
                        KNeighborsClassifier(
                            n_neighbors=5, weights="uniform", n_jobs=2
                        ),
                    ),
                ]
            ),
            True,
        ),
        (
            "RFClass",
            RandomForestClassifier(
                n_estimators=50,
                max_depth=20,
                min_samples_leaf=5,
                n_jobs=1,
                random_state=42,
            ),
            False,
        ),
        (
            "ETClass",
            ExtraTreesClassifier(
                n_estimators=60,
                max_depth=None,  # depth is limited by max_leaf_nodes instead
                max_leaf_nodes=20000,  # hard cap on tree size = predictable RAM
                min_samples_leaf=2,
                class_weight="balanced_subsample",
                n_jobs=1,  # more jobs = more RAM at the same time
                random_state=42,
            ),
            False,
        ),
        (
            "LGBMCl",
            LGBMClassifier(
                objective="multiclass",
                n_estimators=400,
                learning_rate=0.1,
                num_leaves=127,
                max_depth=-1,
                min_child_samples=20,
                subsample=0.8,
                subsample_freq=1,
                colsample_freq=0.8,
                class_weight="balanced",
                n_jobs=2,
                random_state=42,
                verbose=-1,
            ),
            False,
        ),
    ]

    for name, model, use_knn in models:
        print("Training model")
        train_model(name, model, use_knn, d)
        print("Training finished")


if __name__ == "__main__":
    main()
