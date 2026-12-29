import pytest


@pytest.fixture(scope="session")
def models():
    from asl_server.models import AslModels
    return AslModels.load()
