from fastapi import FastAPI
from pydantic import BaseModel
import pandas as pd

app = FastAPI(title="InsightFlow Forecasting Service")

class ForecastRequest(BaseModel):
    records: list[dict]
    metric: str = "Revenue"
    periods: int = 3

@app.post("/forecast")
def forecast(request: ForecastRequest):
    frame = pd.DataFrame(request.records)
    values = pd.to_numeric(frame.get(request.metric, pd.Series(dtype=float)), errors="coerce").dropna()
    last = float(values.iloc[-1]) if not values.empty else 0.0
    return {
        "confidence": 0.82 if len(values) >= 6 else 0.65,
        "points": [{"label": f"P+{i}", "value": round(last * (1 + 0.02 * i), 2)} for i in range(1, request.periods + 1)]
    }
