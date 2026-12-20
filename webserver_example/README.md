`webserver_example.py` is a local sample webserver, written in Python using the Flask framework. It can be used in conjunction with the [HTTP POST Data Handler](https://github.com/immersivecognition/unity-experiment-framework/wiki/HTTP-POST-setup). It accepts incoming POST requests, and writes the data contained in the form to a file. It uses Basic HTTP authentication.

Install the dependencies from this directory.

```sh
python -m pip install -r requirements.txt
```

Before starting the server, set `UXF_USERNAME`, `UXF_PASSWORD`, and, if needed, `UXF_OUTPUT_DIR`. `UXF_ALLOWED_ORIGINS` is a comma-separated list of allowed browser origins. Use the default `*` for local testing only. The server rejects absolute and traversal paths and keeps every write below the configured output directory.

## Run locally

Start the Flask development server and set the UXF handler's URL to `http://127.0.0.1:5000/form`. The development server listens on the loopback interface, so this URL works when the Unity player or browser runs on the same machine.

```sh
python webserver_example.py
```

## Run on a remote host

On EC2 or another remote machine, run the Flask application with [Waitress](https://flask.palletsprojects.com/en/stable/deploying/waitress/) and put an HTTPS reverse proxy on the same host. Supply the server credentials through your deployment's secret-management system. For WebGL, set `UXF_ALLOWED_ORIGINS` to the origin of the experiment page, such as `https://experiment.example.com`. Include the scheme and any non-default port, and omit the path.

```sh
python -m pip install waitress
waitress-serve --host 127.0.0.1 --port 8000 webserver_example:app
```

Configure the reverse proxy to accept inbound HTTPS and forward `/form` to `http://127.0.0.1:8000/form`. Set the UXF handler's URL to the proxy's public URL, such as `https://upload.example.com/form`, and configure Basic HTTP authentication with the matching credentials. Use dedicated sample credentials and synthetic data when testing a WebGL deployment. Anyone with access to the build can inspect its embedded HTTP credentials.
