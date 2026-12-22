# Guide to Forester

Forester is a .NET application for prediction of cover types based on user inputs.

The pipelines inside of the project are written for Azure Devops, as per subject requirements.

## Architecture 

```text
foresterService/
├──  Forester.API/
│    └── Components/
│       ├── Layout/
│       └── Pages/
├── Forester.Application/
│   ├── DTOs/
│   ├── Exceptions/
│   ├── Extensions/
│   ├── Interfaces/
│   ├── Helper/
│   ├── Mapper/
│   ├── Options/
│   └── Services/
├── Forester.DAL/
│   ├── Data/
│   ├── Extensions/
│   ├── Migrations/
│   └── Repos/
├── Forester.Domain/
│     ├── Entities/
│     └── Interfaces/
└──dockerfile


forester-data/
├── forester.db
└── keys/

mlflow-data/
├── mlflow.db
└── mlruns/

mlflow-server/
└── dockerfile

mlService/
├── app/
├── requirements.txt
├── data/
├── tests/
└── dockerfile

pipelines/
├── azure-dotnet-pipeline.yaml
├── azure-dotnet-pipeline.yaml
├── release-pipeline.yaml
└── templates/
    └──deploy.yaml 

docker-compose.yaml

docker-compose.deploy.yaml

```

## Forester MLService 
The connections for starting the application does not need to be changed inside the mlService directory

The GUI for the model registry can be accessed on localhost:5001
 
The champion model can be accessed on on localhost:8000
For more detailed overview access Swagger UI on localhost:8000/docs

## Forester Web Service
Connection string for local and container start will be automatically recognized

Application will try to load an env variable from the dockerfile and use localhost it it does not find it 

Developer does not need to change the connection string manually anymore

### Local start 
Before running the web application, make sure the registry and then the fastAPI is activated inside the virtual environment - in that order

Run local mlRegistry: 
```bash
mlflow server --host 127.0.0.1 --port 5001
```
Run fastAPI (from mlService/app)
```bash
python -m uvicorn main:app --host 0.0.0.0 --port 8000 --reload
```

Run the Web application from an IDE 

### Container start 

For starting the container locally the docker-compose.yaml is used.

Running the application requires a key from the Infisical vault. For demonstration purposes, if the application is started locally and the key has not been injected, the application uses a local key instead of the real one. The key is set in the docker-compose.yaml.

To use the application with the local key run 
```bash
docker compose up --build

docker compose down -v
```

To start the application with a real key, Infisical secrets needs to be injected into the code first.

The docker-compose.deploy.yaml can only use these keys and results in the following errror if they are not fetched: 
```text
error while interpolating services.fastapi-container.environment.[]: required variable ML_SERVICE_API_KEY is missing a value: ML_SERVICE_API_KEY is not set
error while interpolating services.forester-web-application.environment.[]: required variable ML_SERVICE_API_KEY is missing a value: ML_SERVICE_API_KEY is not set
```


## With Infisical Secret Keys (optional for local starting)
Install Infisical CLI:
```bash
curl -1sLf 'https://artifacts-cli.infisical.com/setup.deb.sh' | sudo -E bash
sudo apt install infisical
infisical --version
```

```bash
infisical login 
infisical run --projectId 07511ade-05f0-4ee0-b46f-2f710aa9ade2 --env=dev --path=/app -- docker compose up --build
```

Check the container status with
`docker ps -a`

Permanently remove the containers at once by
```bash
infisical run --projectId 07511ade-05f0-4ee0-b46f-2f710aa9ade2 --env=dev --path=/app -- docker compose down -v
```
Check all of the running projects with 
```bash
docker compose ls -a
```

Stop a project, but keep containers and data
```bash
docker compose -p <porject-name> stop
```

Remove containres and network, but keep data volumes 
```bash
docker project -p <project-name> down
```


Remove containres, netowrk and data
```bash
docker project -p <project-name> down -v
```

### Registry fill

#### Local start 

If there are no models available in the registry, run the train.py script inside the mlService/app in a venv:
`python train.py`
The script currently trains 4 models with tailored parameters: KNeighborsClassifier, RandomForrestClassifier, ExtraForestClassifier and LGBMClassifier 


##### No champion
If there are models in the registry, but no champion, you can crown the first champion from inside mlService/app in a .venv
`python promote.py`
This script will crown the latest trained model if no champion exists, or compare the newly trained models's macro-f1 score again the current champion's. If the new macro-f1 + by at least 0.02 greater, a new champion is crowned

##### Training data
This project includes DVC (GDrive)

 Set up the dvc locally by running
`dvc remote modify --local storage gdrive_client_id {your_client_id}`
`dvc remote modify --local storage gdrive_client_secret {your_client_secret}` 

Then run `dvc pull` in the mlService/data

#### Project start 

Position youself in the project root, and make sure you are inside a virtual environement.

```bash
docker ps --format "table {{.Names}}\t{{.Ports}}" 

export MLFLOW_TRACKING_URI=http://localhost:<mlflow-host-port> #get this from the previous command
export TRAIN_DATA_PATH=$(pwd)/mlService/data/sample.csv
export KNN_TRAIN_SIZE=56

python mlService/app/train.py
python mlService/app/promote.py
```

### Deployment 

There are two environements in Azure Devops: Development and production

Development ports: 
- mlflow: 18082
- forester-web-app: 18080
- ml-service: 18081

Production ports: 
- mlflow: 28082
- forester-web-app: 28080
- ml-service: 28081

# Author

Student project for **Primijenjeni DevOps i MlOps**

- Name: Nina Firšt