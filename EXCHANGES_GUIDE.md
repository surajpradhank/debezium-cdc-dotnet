# Debezium CDC with .NET and RabbitMQ

A complete Change Data Capture (CDC) system using Debezium, PostgreSQL, .NET API, RabbitMQ, and Seq logging.

---

## 🔀 RabbitMQ Exchanges - What You Need to Know

### **What is an Exchange?**

An **Exchange** is RabbitMQ's "post office" - it receives messages from producers and routes them to queues.

```
Producer (Debezium)
    ↓ publishes message
    ↓
Exchange (product-updates)
    ↓ routes to bound queues
    ↓
Queues ← receive copies
    ↓ store independently
    ↓
Consumers ← pull from queues
```

### **Who Creates the Exchange? Why?**

**Debezium Server** automatically creates the `product-updates` exchange when it starts.

**From docker-compose.yml:**
```yaml
debezium:
  environment:
    - DEBEZIUM_SINK_RABBITMQ_EXCHANGE=product-updates
```

**What happens:**
1. Debezium starts and connects to RabbitMQ
2. Checks if exchange `product-updates` exists
3. If not, creates it automatically (type: fanout)
4. Publishes all captured CDC events to this exchange

**Can you create it manually?**
Yes! RabbitMQ Management UI:
```
1. Go to http://localhost:15672
2. Login: guest/guest
3. Exchanges tab → Add a new exchange
4. Name: product-updates, Type: fanout
5. Click Add exchange
```

### **4 Exchange Types - We Use FANOUT**

| Type | Behavior | Perfect For |
|------|----------|-------------|
| **FANOUT** ✓ | Sends to ALL bound queues (ignores routing key) | Broadcast/one-to-many |
| DIRECT | Routes by exact routing key match | Targeted delivery |
| TOPIC | Routes by wildcard patterns (e.g., `orders.*`) | Hierarchical routing |
| HEADERS | Routes by message header values | Complex logic |

**Why FANOUT for our project?**
```
✓ One source (Debezium) publishes to many destinations
✓ All subscribers need the same events
✓ No filtering needed (all product changes matter)
✓ Simple to add new consumers (just bind new queue)
✓ No complex routing rules needed
```

### **Exchange vs Queue - Key Difference**

| Aspect | Exchange | Queue |
|--------|----------|-------|
| **What is it** | Router/post office | Storage/mailbox |
| **Created by** | Producer (Debezium) | Consumer/admin |
| **Responsibility** | Routes messages | Holds messages |
| **Stores data** | No | Yes |
| **Connected to** | Producers publish to it | Consumers pull from it |

**Analogy:**
- Exchange = Post office (sorts mail by destination)
- Queue = Individual mailbox (holds sorted mail)
- Producer = Person mailing letter
- Consumer = Person checking mailbox

### **Bindings - Connecting Exchange to Queues**

A **binding** is the connection between an exchange and a queue.

**In our code (MassTransit):**
```csharp
// Creates a binding: Exchange → Queue
e.Bind("product-updates", x =>
{
    x.ExchangeType = "fanout";  // Exchange type
});

// This binding connects:
// Exchange "product-updates" ──→ Queue "product-updates"
```

**In RabbitMQ UI:**
```
1. Go to http://localhost:15672
2. Exchanges tab → click "product-updates"
3. Bindings section shows all queues connected to this exchange
```

### **How Messages Flow Through Exchange**

```
1. Database change occurs
   └─ INSERT: {id: 70, name: "Salad", price: 310}

2. Debezium captures change
   └─ Reads PostgreSQL WAL

3. Debezium publishes to exchange
   ├─ Exchange name: "product-updates"
   ├─ Routing key: "product-updates"
   └─ Message body: {id: 70, name: "Salad", ...}

4. Fanout exchange routes message
   └─ Ignores routing key (fanout broadcasts to ALL)
   └─ Sends copy to all bound queues:
      ├─ product-updates
      └─ product-updates-monitor

5. Each queue stores message independently
   ├─ product-updates queue:
   │  └─ Has ProductChangeConsumer
   │  └─ Consumer pulls message
   │  └─ Logs: "Received CDC event..."
   │  └─ Auto-acknowledges (message removed)
   │
   └─ product-updates-monitor queue:
      └─ No consumer
      └─ Messages accumulate
      └─ Developers view via RabbitMQ UI
```

### **Multiple Queues from One Exchange**

```
    product-updates Exchange
           ↓
    ┌──────┴──────────────────┐
    ↓                         ↓
product-updates    product-updates-monitor
(Queue 1)          (Queue 2)
↓                  ↓
Has consumer       No consumer
pulls messages     messages stay
removes after use  visible in UI
```

### **Why Multiple Queues?**

**Problem: Single Queue**
```
queue ← Consumer A pulls message
     ← Consumer B needs same message? TOO LATE!
     ← Message is gone!
```

**Solution: Multiple Queues + Exchange**
```
Exchange broadcasts to multiple queues
    ↓
Queue 1 gets copy → Consumer A
Queue 2 gets copy → Consumer B  
Queue 3 gets copy → Consumer C
    ↓
Each queue is independent
Each consumer works at own pace
No conflicts!
```

### **Viewing in RabbitMQ UI**

**Steps to view messages:**
```
1. Go to http://localhost:15672
2. Login: guest/guest
3. Click Exchanges tab
4. Click "product-updates" exchange
5. View Bindings section:
   - product-updates (bound)
   - product-updates-monitor (bound)
6. Click each queue to see messages
```

**What you'll see:**
- `product-updates`: 0 messages (consumed immediately by API)
- `product-updates-monitor`: Multiple messages (accumulating for viewing)

### **CLI Commands**

```powershell
# List all exchanges and their types
docker exec RabbitMq rabbitmqctl list_exchanges

# List all bindings (exchange ↔ queue connections)
docker exec RabbitMq rabbitmqctl list_bindings

# Delete an exchange (unbinds all queues)
docker exec RabbitMq rabbitmqctl delete_exchange product-updates

# Purge all messages from a queue
docker exec RabbitMq rabbitmqctl purge_queue product-updates

# Check queue depth (number of messages)
docker exec RabbitMq rabbitmqctl list_queues name messages
```

---

## Real-World Message Flow

```
Time: 01:10:00 - Product Created
    ↓
Debezium publishes:
    {
      "id": 70,
      "name": "Sleek Soft Salad",
      "price": 310.71
    }
    ↓
Exchange: product-updates (fanout) routes to:
    ├─ product-updates queue
    └─ product-updates-monitor queue
    ↓
Queue 1 (product-updates):
    └─ ProductChangeConsumer receives
    └─ Logs to Seq
    └─ Auto-acks message
    └─ Message removed from queue

Queue 2 (product-updates-monitor):
    └─ No consumer
    └─ Message persists
    └─ Developer views via UI
    └─ Verifies flow is working
```

---
