# Keycloak with the Rotamo realm baked in. The AppHost starts it with `start-dev --import-realm`, so the realm is
# imported on every start and no data volume is needed.
FROM quay.io/keycloak/keycloak:26.8.4-2

COPY realm-rotamo.json /opt/keycloak/data/import/
# The sign-in page of the realm (loginTheme in the realm file), with the look of the back office.
COPY themes/ /opt/keycloak/themes/
