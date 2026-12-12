# OpenBao in dev mode (in-memory, unsealed, HTTP) with a seed script. For local development only: nothing is
# persisted, so the seed runs again on every start.
FROM openbao/openbao:2.7.3

# The scripts run through sh, so they need no execute bit: COPY --chmod needs BuildKit, which the Testcontainers image
# builder does not use, and the image runs as a non-root user.
COPY entrypoint.sh seed.sh /opt/rotamo/

# BAO_DEV_ROOT_TOKEN_ID is required and is provided by the AppHost (or the Compose .env file).
ENV BAO_ADDR=http://127.0.0.1:8200

EXPOSE 8200
ENTRYPOINT ["/bin/sh", "/opt/rotamo/entrypoint.sh"]
