import os
import secrets

import mlflow.sklearn
from fastapi import Depends, FastAPI, Header, HTTPException
from mlflow import MlflowClient
from mlflow.exceptions import MlflowException
from pydantic import BaseModel

app = FastAPI()
NAME = "cover-classifier"

tracking_uri = os.getenv("MLFLOW_TRACKING_URI", "http://localhost:5001")

mlflow.set_tracking_uri(tracking_uri)

model = None
model_name_alias = "No model loaded yet"


def load_champion():
    global model, model_name_alias
    client = MlflowClient()
    try:
        try:
            client.get_model_version_by_alias(NAME, "champion")
        except MlflowException:
            versions = client.search_model_versions(f"name='{NAME}'")
            if not versions:
                print("No trained models in the registry yet")
                return
            latest = max(versions, key=lambda v: int(v.version))
            client.set_registered_model_alias(NAME, "champion", latest.version)

        version = client.get_model_version_by_alias(NAME, "champion")
        model = mlflow.sklearn.load_model(f"models:/{NAME}@champion")
        model_name_alias = f"{NAME} v{version.version} (champion)"
    except MlflowException as e:
        print(f"WARNING: could not load the champion model: {e}")
        model = None


load_champion()


class InputData(BaseModel):
    Elevation: int
    Aspect: int
    Slope: int
    Horizontal_Distance_To_Hydrology: int
    Vertical_Distance_To_Hydrology: int
    Horizontal_Distance_To_Roadways: int
    Hillshade_9am: int
    Hillshade_Noon: int
    Hillshade_3pm: int
    Horizontal_Distance_To_Fire_Points: int
    Wilderness_Area: int
    Soil_Type: int


def require_api_key(x_api_key: str = Header(default="")):
    expected = os.environ.get("ML_SERVICE_API_KEY", "")
    if not expected or not secrets.compare_digest(x_api_key, expected):
        raise HTTPException(status_code=401, detail="Invalid API key")


@app.get("/health")
def home():
    return {
        "message": "The model is ready for your predictions",
        "model": model_name_alias,
    }


@app.get("/info")
def info():
    return {"model": model_name_alias}


@app.post("/predict/single", dependencies=[Depends(require_api_key)])
def predict(data: InputData):
    if model is None:
        load_champion()
    if model is None:
        raise HTTPException(status_code=503, detail="No champion model available yet")

    wilderness_area_binary = [
        1 if data.Wilderness_Area == i else 0 for i in range(1, 5)
    ]
    soil_binary = [1 if data.Soil_Type == i else 0 for i in range(1, 41)]

    sample = [
        [
            data.Elevation,
            data.Aspect,
            data.Slope,
            data.Horizontal_Distance_To_Hydrology,
            data.Vertical_Distance_To_Hydrology,
            data.Horizontal_Distance_To_Roadways,
            data.Hillshade_9am,
            data.Hillshade_Noon,
            data.Hillshade_3pm,
            data.Horizontal_Distance_To_Fire_Points,
            *wilderness_area_binary,
            *soil_binary,
        ]
    ]
    prediction = model.predict(sample)
    return {"prediction": int(prediction[0])}


class BatchInputData(BaseModel):
    instances: list[InputData]


@app.post("/predict/batch", dependencies=[Depends(require_api_key)])
def predictBatch(data_list: BatchInputData):
    if model is None:
        load_champion()
    if model is None:
        raise HTTPException(status_code=503, detail="No champion model available yet")

    samples = []

    for data in data_list.instances:
        wilderness_area_binary = [
            1 if data.Wilderness_Area == i else 0 for i in range(1, 5)
        ]
        soil_binary = [1 if data.Soil_Type == i else 0 for i in range(1, 41)]

        sample = [
            data.Elevation,
            data.Aspect,
            data.Slope,
            data.Horizontal_Distance_To_Hydrology,
            data.Vertical_Distance_To_Hydrology,
            data.Horizontal_Distance_To_Roadways,
            data.Hillshade_9am,
            data.Hillshade_Noon,
            data.Hillshade_3pm,
            data.Horizontal_Distance_To_Fire_Points,
            *wilderness_area_binary,
            *soil_binary,
        ]
        samples.append(sample)

    predictions = model.predict(samples)
    return {"predictions": [int(p) for p in predictions]}
