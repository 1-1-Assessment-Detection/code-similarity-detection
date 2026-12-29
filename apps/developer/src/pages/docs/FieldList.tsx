import { cx } from '../../lib/cx'
import type { Field } from './content'
import styles from './FieldList.module.css'

export function FieldList({ title, fields }: { title: string; fields: Field[] }) {
  return (
    <div>
      <h3 className={styles.title}>{title}</h3>
      <dl>
        {fields.map(({ name, required, description }) => (
          <div key={name} className={styles.field}>
            <dt className={styles.name}>
              <code className={styles.code}>{name}</code>
              {required !== undefined && (
                <span className={cx(styles.badge, required && styles.required)}>
                  {required ? 'Bắt buộc' : 'Không bắt buộc'}
                </span>
              )}
            </dt>
            <dd className={styles.description}>{description}</dd>
          </div>
        ))}
      </dl>
    </div>
  )
}
