/* Fix CLIENTES.ATIVO migration */

/* 1. Drop the blocking index */
DROP INDEX IDX_CLIENTES_ATIVO_DATA_ULTIMA;

/* 2. Drop the old BOOLEAN ATIVO column (we already have ATIVO_NEW as SMALLINT) */
ALTER TABLE CLIENTES DROP ATIVO;

/* 3. Rename ATIVO_NEW to ATIVO */
ALTER TABLE CLIENTES ALTER COLUMN ATIVO_NEW TO ATIVO;

/* 4. Recreate the index (optional, but good for performance if it was there) */
CREATE INDEX IDX_CLIENTES_ATIVO_DATA_ULTIMA ON CLIENTES (ATIVO, DATA_ULTIMA_COMPRA);

COMMIT;
