# Debezium CDC with .NET and RabbitMQ

Real-time **Change Data Capture (CDC)** system using Debezium, PostgreSQL, .NET Core API, RabbitMQ, and Seq logging. Automatically capture database changes and publish them as events.

## 🎯 What This Does

- **Captures** database changes in real-time (INSERT, UPDATE, DELETE)
- **Publishes** changes to RabbitMQ as JSON events
- **Processes** events in your .NET application
- **Logs** everything with structured logging and tracing

## 🏗️ How It Works

```
Database Changes
      ↓
PostgreSQL WAL
      ↓
Debezium Server (reads changes)
      ↓
RabbitMQ Exchange (broadcasts events)
      ↓
Your .NET API (consumes events)
      ↓
Structured Logs (Seq)
```

## 🚀 Quick Start

### Prerequisites
- Docker & Docker Compose
- Git

### Setup (2 commands)

```bash
git clone https://github.com/your-repo/Debezium.git
cd Debezium
docker-compose up -d --build
```

That's it! Services will start automatically:
- **PostgreSQL** - Database with CDC enabled
- **RabbitMQ** - Message broker with UI
- **Debezium** - CDC connector
- **Seq** - Structured logging
- **.NET API** - Your application

## 📊 Access Points

| Service | URL | Credentials |
|---------|-----|-------------|
| **API / Swagger** | http://localhost:5000/swagger | - |
| **RabbitMQ UI** | http://localhost:15672 | guest/guest |
| **Logs & Traces** | http://localhost:5341 | - |

## 📁 Project Structure

```
Debezium/
├── docker-compose.yml              # All services orchestration
├── Products.Api/                   # .NET Core application
│   ├── Program.cs                  # Setup & configuration
│   ├── ProductGeneratorService.cs  # Test data generator
│   ├── Consumers/
│   │   └── ProductChangeConsumer.cs # CDC event handler
│   └── Models/
│       └── Product.cs              # Data model
```

## 🔄 Data Flow Explained

1. **Generate**: ProductGeneratorService creates sample products
2. **Store**: Data written to PostgreSQL
3. **Detect**: Debezium reads PostgreSQL WAL (Write-Ahead Log)
4. **Transform**: Changes converted to JSON format
5. **Publish**: Events sent to RabbitMQ exchange
6. **Queue**: Messages routed to consumer queues
7. **Consume**: ProductChangeConsumer processes events
8. **Log**: All activity logged to Seq

## 🔌 Technology Stack

| Technology | Purpose |
|-----------|---------|
| **PostgreSQL** | Database with CDC/WAL support |
| **Debezium** | Real-time CDC engine |
| **RabbitMQ** | Event message broker |
| **.NET Core** | Application framework |
| **MassTransit** | Message bus abstraction |
| **Seq** | Structured logging |
| **Docker** | Container orchestration |

## ✨ Key Features

✅ **Zero Application Code** - No manual event publishing needed  
✅ **Real-Time** - Changes captured instantly  
✅ **Reliable** - Message persistence with RabbitMQ  
✅ **Decoupled** - Producers and consumers independent  
✅ **Observable** - Full audit trail with Seq  
✅ **Easy Setup** - Single docker-compose command  

## 🔗 RabbitMQ Exchanges Explained

Curious how RabbitMQ exchanges work? See [**EXCHANGES_GUIDE.md**](EXCHANGES_GUIDE.md) for:
- Exchange types explained (Fanout, Direct, Topic, Headers)
- How bindings connect exchanges to queues
- Message routing flow with diagrams
- Multi-queue architectures

## 🐛 Common Issues & Solutions

### Services not starting?
```bash
docker-compose down -v
docker-compose up -d --build
```

### No messages in RabbitMQ?
Check logs:
```bash
docker-compose logs debezium --tail 50
docker-compose logs products-api --tail 50
```

### Want to see database records?
```bash
docker exec -it PostgresSql psql -U postgres -d debeziumdb
SELECT * FROM public."Products";
```

## �️ View Messages in RabbitMQ

**Create Monitoring Queue** (if not exists):

1. Go to http://localhost:15672
2. Login: guest / guest
3. **Queues and Streams** tab
4. Add a new queue named `product-updates-monitor`
5. Go to **Exchanges** tab → `product-updates`
6. **Bindings** section → Add binding to `product-updates-monitor`
7. Click on `product-updates-monitor` queue
8. **Get messages** section:
   - Ack Mode: `Nack message requeue true`
   - Click **Get Message(s)**

This lets you inspect messages without consuming them!

## �📚 Learn More

- [Debezium Documentation](https://debezium.io/documentation/)
- [RabbitMQ Concepts](https://www.rabbitmq.com/tutorials/amqp-concepts)
- [PostgreSQL CDC](https://wiki.postgresql.org/wiki/Replication,_Clustering,_and_Connection_Pooling)
- [Change Data Capture Pattern](https://martinfowler.com/articles/patterns-of-distributed-systems/change-data-capture.html)

## 📖 Detailed RabbitMQ Exchange Guide

For an in-depth explanation of how RabbitMQ exchanges work in this project, **see [EXCHANGES_GUIDE.md](EXCHANGES_GUIDE.md)**

## 🎯 Use Cases

**Perfect for:**
- 📊 Real-time analytics pipelines
- 🔄 Multi-system data synchronization
- 📝 Event sourcing & audit logs
- 🏠 Microservices architectures
- 💾 Cache invalidation strategies
- 🔍 Search index updates

---

**Ready to get started?** Just run `docker-compose up -d --build` and visit http://localhost:5000/swagger!
