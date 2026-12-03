"""ERP ficticio accesible en la red interna de Docker Compose."""
import json
from http.server import BaseHTTPRequestHandler, HTTPServer

failed = set()


class Erp(BaseHTTPRequestHandler):
    def do_GET(self):
        catalog = {
            "/customers/CLI-DEMO": dict(customerCode="CLI-DEMO", customerName="Cliente Demo", active=True),
            "/products/SKU-DEMO": dict(sku="SKU-DEMO", description="Servicio Demo",
                                       listPrice=1990, currency="CLP", active=True),
        }
        data = catalog.get(self.path)
        if data is None:
            self.send_error(404)
            return
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(json.dumps(data).encode())

    def do_POST(self):
        parts = self.path.strip("/").split("/")
        if len(parts) != 3 or parts[0] != "orders" or parts[2] != "ack":
            self.send_error(404)
            return
        ref = parts[1]
        if ref.startswith("ACK-") and ref not in failed:
            failed.add(ref)
            self.send_error(409)
            return
        self.send_response(204)
        self.end_headers()


if __name__ == "__main__":
    HTTPServer(("", 8000), Erp).serve_forever()
