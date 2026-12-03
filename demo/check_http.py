"""Prueba la API de Compose por HTTP con referencias ficticias nuevas."""
import json
import os
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from threading import Barrier
from urllib.request import Request, urlopen
from uuid import uuid4

url = f"http://127.0.0.1:{os.getenv('DEMO_PORT', '8080')}/api/sync/orders"
template = json.loads(Path(__file__).with_name("order.json").read_text())


def send(reference):
    data = json.dumps(dict(template, orderNo=reference)).encode()
    request = Request(url, data, {"Content-Type": "application/json"})
    with urlopen(request, timeout=30) as response:
        return response.status, json.load(response)


def verify():
    reference = f"PAR-{uuid4().hex}"
    gate = Barrier(2)

    def concurrent_send():
        gate.wait(timeout=10)
        return send(reference)

    with ThreadPoolExecutor(2) as pool:
        futures = [pool.submit(concurrent_send) for _ in range(2)]
        results = sorted(future.result() for future in futures)
    assert [status for status, _ in results] == [200, 201], results
    repeat, created = (body for _, body in results)
    assert repeat["alreadyProcessed"] and not created["alreadyProcessed"]
    assert repeat["id"] == created["id"] and created["total"] == 5373
    print(f"{reference}: HTTP 201 y 200, mismo ID {created['id']}, total 5373")

    reference = f"ACK-{uuid4().hex}"
    first, pending = send(reference)
    assert first == 201 and pending["status"] == "Synced" and not pending["acknowledged"]
    second, recovered = send(reference)
    assert second == 200 and recovered["acknowledged"] and recovered["alreadyProcessed"]
    with urlopen(f"{url}/{reference}", timeout=10) as response:
        stored = json.load(response)
    assert stored["status"] == "Confirmed" and stored["id"] == pending["id"] == recovered["id"]
    print(f"{reference}: HTTP 201 Synced, HTTP 200 Confirmed, GET confirma ID {stored['id']}")


if __name__ == "__main__":
    verify()
