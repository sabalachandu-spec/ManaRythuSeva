# Mana Rythu Seva web

The Angular application provides the public marketplace, farmer and buyer workspaces, and the first administration screens. English and Telugu use one shared translation service; the language choice persists in browser storage.

## Development

Start the ASP.NET API first, then run the frontend from this directory:

```powershell
npm start
```

Open `http://localhost:4200/`. The API base URL is `http://localhost:5246`; its `Cors:AllowedOrigins` setting must include the frontend origin.

## Available screens

- Public home, About, marketplace, listing details, login, and registration.
- Farmer dashboard, own listings, listing creation, incoming offers, orders, and storage guidance.
- Buyer dashboard, product search, offer submission, orders, and transaction history.
- Administration dashboard, order monitoring, and reports. User/product approvals and quality verification are UI placeholders until the backend workflows are implemented.

New accounts can register as farmers or buyers. Admin accounts must be provisioned by an operator.

## Validation

```powershell
npm run build
npm test -- --watch=false
```
