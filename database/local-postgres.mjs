import EmbeddedPostgres from 'embedded-postgres'
import { existsSync } from 'node:fs'
import { resolve } from 'node:path'
const password=process.env.BHOOMIIQ_DB_PASSWORD
if(!password||password.length<12)throw new Error('Set BHOOMIIQ_DB_PASSWORD to a local-only password of at least 12 characters.')
const databaseDir=resolve(process.env.BHOOMIIQ_DB_DIR||'./.local-db')
const pg=new EmbeddedPostgres({databaseDir,user:'postgres',password,port:Number(process.env.BHOOMIIQ_DB_PORT||5437),persistent:true,authMethod:'scram-sha-256',initdbFlags:['--encoding=UTF8','--locale=C'],autoRehydrateSymlinks:true,postgresFlags:['-h','127.0.0.1','-c','unix_socket_directories=']})
if(!existsSync(resolve(databaseDir,'PG_VERSION')))await pg.initialise()
await pg.start()
const client=pg.getPgClient()
await client.connect()
const existing=await client.query("SELECT 1 FROM pg_database WHERE datname='bhoomiiq'")
await client.end()
if(!existing.rowCount)await pg.createDatabase('bhoomiiq')
console.log('BhoomiIQ local PostgreSQL ready at 127.0.0.1:'+Number(process.env.BHOOMIIQ_DB_PORT||5437))
let stopping=false
const stop=async()=>{if(stopping)return;stopping=true;await pg.stop();process.exit(0)}
process.on('SIGINT',stop);process.on('SIGTERM',stop)
